document.addEventListener("DOMContentLoaded", () => {

    const carsList = document.getElementById("carsList");
    const carsCount = document.getElementById("carsCount");
    const carsSearch = document.getElementById("carsSearch");
    const carsMessage = document.getElementById("carsMessage");

    const addCarButton = document.getElementById("addCarButton");
    const carForm = document.getElementById("carForm");
    const saveCarButton = document.getElementById("saveCarButton");

    const carModalElement = document.getElementById("carModal");
    const deleteModalElement = document.getElementById("deleteCarModal");

    const confirmDeleteButton =
        document.getElementById("confirmDeleteCarButton");

    if (!carsList || !carForm) return;

    const carModal = new bootstrap.Modal(carModalElement);
    const deleteModal = new bootstrap.Modal(deleteModalElement);

    let allCars = [];
    let canManageCars = false;
    let selectedDeleteCarId = null;

    // ==========================================
    // PAGALBINĖS FUNKCIJOS
    // ==========================================

    function getValue(object, property) {
        if (!object) return undefined;

        const pascal =
            property.charAt(0).toUpperCase() + property.slice(1);

        return object[property] ?? object[pascal];
    }

    function escapeHtml(value) {
        return String(value ?? "").replace(/[&<>"']/g, character => ({
            "&": "&amp;",
            "<": "&lt;",
            ">": "&gt;",
            '"': "&quot;",
            "'": "&#039;"
        })[character]);
    }

    function showMessage(message, type = "success") {
        carsMessage.textContent = message;
        carsMessage.className = `cars-message ${type}`;

        window.scrollTo({
            top: 0,
            behavior: "smooth"
        });
    }

    function clearMessage() {
        carsMessage.textContent = "";
        carsMessage.className = "cars-message";
    }

    function clearSession() {
        sessionStorage.removeItem("autocare.accessToken");
        sessionStorage.removeItem("autocare.refreshToken");
        sessionStorage.removeItem("autocare.accessTokenExpiresAt");
        sessionStorage.removeItem("autocare.refreshTokenExpiresAt");
    }

    // ==========================================
    // REFRESH TOKEN
    // ==========================================

    async function refreshAccessToken() {
        const refreshToken =
            sessionStorage.getItem("autocare.refreshToken");

        if (!refreshToken) return false;

        try {
            const response = await fetch("/api/auth/refresh", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    refreshToken: refreshToken
                })
            });

            if (!response.ok) return false;

            const data = await response.json();

            const accessToken =
                getValue(data, "accessToken");

            const newRefreshToken =
                getValue(data, "refreshToken");

            if (!accessToken || !newRefreshToken) {
                return false;
            }

            sessionStorage.setItem(
                "autocare.accessToken",
                accessToken
            );

            sessionStorage.setItem(
                "autocare.refreshToken",
                newRefreshToken
            );

            sessionStorage.setItem(
                "autocare.accessTokenExpiresAt",
                getValue(data, "accessTokenExpiresAt") ?? ""
            );

            sessionStorage.setItem(
                "autocare.refreshTokenExpiresAt",
                getValue(data, "refreshTokenExpiresAt") ?? ""
            );

            return true;

        } catch (error) {
            console.error("Token atnaujinimo klaida:", error);
            return false;
        }
    }

    // ==========================================
    // API REQUEST
    // ==========================================

    async function apiRequest(url, options = {}, allowRefresh = true) {

        const accessToken =
            sessionStorage.getItem("autocare.accessToken");

        const headers = new Headers(options.headers || {});

        if (accessToken) {
            headers.set("Authorization", `Bearer ${accessToken}`);
        }

        if (options.body && !headers.has("Content-Type")) {
            headers.set("Content-Type", "application/json");
        }

        const response = await fetch(url, {
            ...options,
            headers: headers
        });

        if (response.status === 401 && allowRefresh) {

            const refreshed = await refreshAccessToken();

            if (refreshed) {
                return apiRequest(url, options, false);
            }

            clearSession();

            window.location.href = "/login";

            throw new Error("Sesija baigėsi. Prisijunkite iš naujo.");
        }

        return response;
    }

    async function readResponse(response) {

        const text = await response.text();

        let data = null;

        if (text) {
            try {
                data = JSON.parse(text);
            } catch {
                data = text;
            }
        }

        if (!response.ok) {

            let message = "Nepavyko atlikti operacijos.";

            if (typeof data === "string") {
                message = data;
            } else if (data?.message || data?.Message) {
                message = data.message ?? data.Message;
            } else if (data?.title) {
                message = data.title;
            } else if (data?.errors) {

                const errors = data.errors;

                message = Array.isArray(errors)
                    ? errors.join(" ")
                    : Object.values(errors).flat().join(" ");
            }

            throw new Error(message);
        }

        return data;
    }

    // ==========================================
    // USER PERMISSIONS
    // ==========================================

    async function loadUserPermissions() {

        const response = await apiRequest("/api/auth/me");

        const user = await readResponse(response);

        const roles = getValue(user, "roles") ?? [];

        canManageCars = roles.some(role =>
            ["Admin", "User"].includes(role)
        );

        // Mechanikas gali peržiūrėti, bet negali valdyti automobilių.
        if (!canManageCars) {
            addCarButton.classList.add("d-none");
        }
    }

    // ==========================================
    // LOAD CARS
    // ==========================================

    async function loadAllCars() {

        const pageSize = 100;

        const firstResponse = await apiRequest(
            `/api/cars?page=1&pageSize=${pageSize}`
        );

        const firstData = await readResponse(firstResponse);

        const cars = [
            ...(getValue(firstData, "items") ?? [])
        ];

        const totalPages = getValue(firstData, "totalPages") ?? 1;

        for (let page = 2; page <= totalPages; page++) {

            const response = await apiRequest(
                `/api/cars?page=${page}&pageSize=${pageSize}`
            );

            const data = await readResponse(response);

            cars.push(...(getValue(data, "items") ?? []));
        }

        return cars;
    }

    async function reloadCars() {

        carsList.innerHTML = `
            <div class="cars-loading">
                <span class="loading-spinner"></span>
                Kraunami automobiliai...
            </div>
        `;

        try {
            allCars = await loadAllCars();
            renderCars();

        } catch (error) {
            console.error("Automobilių įkėlimo klaida:", error);

            carsList.innerHTML = `
                <div class="cars-empty">
                    <h3>Nepavyko įkelti automobilių</h3>
                    <p>${escapeHtml(error.message)}</p>
                </div>
            `;

            carsCount.textContent = "";
        }
    }

    // ==========================================
    // RENDER CARS
    // ==========================================

    function renderCars() {

        const search = carsSearch.value.trim().toLowerCase();

        const filteredCars = allCars.filter(car => {

            const make = String(getValue(car, "make") ?? "").toLowerCase();
            const model = String(getValue(car, "model") ?? "").toLowerCase();
            const plate = String(getValue(car, "licensePlate") ?? "").toLowerCase();

            return make.includes(search) ||
                model.includes(search) ||
                plate.includes(search);
        });

        carsCount.textContent =
            `Rodoma ${filteredCars.length} iš ${allCars.length} automobilių`;

        if (filteredCars.length === 0) {

            carsList.innerHTML = `
                <div class="cars-empty">

                    <div class="cars-empty-icon">
                        🚗
                    </div>

                    <h3>
                        ${allCars.length === 0
                    ? "Dar neturite automobilių"
                    : "Automobilių nerasta"}
                    </h3>

                    <p>
                        ${allCars.length === 0
                    ? "Pridėkite pirmąjį automobilį į savo kolekciją."
                    : "Pabandykite pakeisti paieškos frazę."}
                    </p>

                </div>
            `;

            return;
        }

        carsList.innerHTML = filteredCars.map(car => {

            const id = Number(getValue(car, "id"));

            const make = escapeHtml(getValue(car, "make"));
            const model = escapeHtml(getValue(car, "model"));
            const year = escapeHtml(getValue(car, "year"));
            const plate = escapeHtml(getValue(car, "licensePlate"));

            const mileage = new Intl.NumberFormat("lt-LT")
                .format(Number(getValue(car, "mileage")) || 0);

            const vin = getValue(car, "vin");

            return `
                <article class="car-card">

                    <div class="car-card-main">

                        <div class="car-card-icon">

                            <svg viewBox="0 0 24 24"
                                 fill="none"
                                 stroke="currentColor"
                                 stroke-width="1.8">

                                <path d="M3 13L5.5 6.5C6 5.2 7 4.5 8.5 4.5H15.5C17 4.5 18 5.2 18.5 6.5L21 13"/>
                                <path d="M2 13H22V19H2V13Z"/>
                                <circle cx="6" cy="19" r="1.5"/>
                                <circle cx="18" cy="19" r="1.5"/>

                            </svg>

                        </div>

                        <div class="car-card-info">

                            <h3>${make} ${model}</h3>

                            <span class="car-card-plate">
                                ${plate}
                            </span>

                            ${vin ? `
                                <div class="car-card-vin">
                                    VIN: ${escapeHtml(vin)}
                                </div>
                            ` : ""}

                        </div>

                    </div>

                    <div class="car-card-details">

                        <span>${year} m.</span>

                        <span>${mileage} km</span>

                    </div>

                    ${canManageCars ? `
                        <div class="car-card-actions">

                        <a href="/cars/${id}"
                            class="car-action-button car-details-link">
                            Peržiūrėti →
                        </a>

                            <button type="button"
                                    class="car-action-button"
                                    data-action="edit"
                                    data-id="${id}">
                                ✎ Redaguoti
                            </button>

                            <button type="button"
                                    class="car-action-button delete"
                                    data-action="delete"
                                    data-id="${id}">
                                🗑 Ištrinti
                            </button>

                        </div>
                    ` : ""}

                </article>
            `;

        }).join("");
    }

    // ==========================================
    // ADD CAR
    // ==========================================

    function openCreateModal() {

        clearMessage();

        carForm.reset();

        document.getElementById("carId").value = "";

        document.getElementById("carModalTitle").textContent =
            "Pridėti automobilį";

        saveCarButton.textContent = "Pridėti automobilį";

        carModal.show();
    }

    addCarButton.addEventListener("click", openCreateModal);

    // ==========================================
    // EDIT CAR
    // ==========================================

    function openEditModal(car) {

        clearMessage();

        carForm.reset();

        document.getElementById("carId").value =
            getValue(car, "id");

        document.getElementById("carMake").value =
            getValue(car, "make") ?? "";

        document.getElementById("carModel").value =
            getValue(car, "model") ?? "";

        document.getElementById("carYear").value =
            getValue(car, "year") ?? "";

        document.getElementById("carPlate").value =
            getValue(car, "licensePlate") ?? "";

        document.getElementById("carVin").value =
            getValue(car, "vin") ?? "";

        document.getElementById("carMileage").value =
            getValue(car, "mileage") ?? "";

        document.getElementById("carModalTitle").textContent =
            "Redaguoti automobilį";

        saveCarButton.textContent = "Išsaugoti pakeitimus";

        carModal.show();
    }

    // ==========================================
    // DELETE CAR
    // ==========================================

    function openDeleteModal(car) {

        selectedDeleteCarId = Number(getValue(car, "id"));

        const carName =
            `${getValue(car, "make")} ${getValue(car, "model")}`;

        document.getElementById("deleteCarDescription").textContent =
            `Ar tikrai norite ištrinti automobilį ${carName}? Šis veiksmas negalės būti atšauktas.`;

        deleteModal.show();
    }

    // Mygtukų paspaudimų apdorojimas
    carsList.addEventListener("click", event => {

        const button = event.target.closest("[data-action]");

        if (!button) return;

        const id = Number(button.dataset.id);

        const car = allCars.find(
            item => Number(getValue(item, "id")) === id
        );

        if (!car) return;

        if (button.dataset.action === "edit") {
            openEditModal(car);
        }

        if (button.dataset.action === "delete") {
            openDeleteModal(car);
        }
    });

    // ==========================================
    // SAVE CAR
    // ==========================================

    carForm.addEventListener("submit", async event => {

        event.preventDefault();

        if (!carForm.reportValidity()) return;

        const carId = document.getElementById("carId").value;

        const carData = {
            make: document.getElementById("carMake").value.trim(),
            model: document.getElementById("carModel").value.trim(),
            year: Number(document.getElementById("carYear").value),
            licensePlate: document.getElementById("carPlate").value.trim(),
            vin: document.getElementById("carVin").value.trim(),
            mileage: Number(document.getElementById("carMileage").value)
        };

        const isEditing = Boolean(carId);

        const originalButtonText = saveCarButton.textContent;

        saveCarButton.disabled = true;
        saveCarButton.textContent = "Išsaugoma...";

        try {

            const url = isEditing
                ? `/api/cars/${carId}`
                : "/api/cars";

            const method = isEditing ? "PUT" : "POST";

            const response = await apiRequest(url, {
                method: method,
                body: JSON.stringify(carData)
            });

            await readResponse(response);

            carModal.hide();

            showMessage(
                isEditing
                    ? "Automobilio duomenys sėkmingai atnaujinti."
                    : "Automobilis sėkmingai pridėtas."
            );

            await reloadCars();

        } catch (error) {

            console.error("Automobilio išsaugojimo klaida:", error);

            showMessage(error.message, "error");

        } finally {

            saveCarButton.disabled = false;
            saveCarButton.textContent = originalButtonText;
        }
    });

    // ==========================================
    // CONFIRM DELETE
    // ==========================================

    confirmDeleteButton.addEventListener("click", async () => {

        if (!selectedDeleteCarId) return;

        confirmDeleteButton.disabled = true;
        confirmDeleteButton.textContent = "Trinama...";

        try {

            const response = await apiRequest(
                `/api/cars/${selectedDeleteCarId}`,
                {
                    method: "DELETE"
                }
            );

            await readResponse(response);

            deleteModal.hide();

            showMessage("Automobilis sėkmingai ištrintas.");

            selectedDeleteCarId = null;

            await reloadCars();

        } catch (error) {

            console.error("Automobilio ištrynimo klaida:", error);

            deleteModal.hide();

            showMessage(error.message, "error");

        } finally {

            confirmDeleteButton.disabled = false;
            confirmDeleteButton.textContent = "Ištrinti";
        }
    });

    // ==========================================
    // SEARCH
    // ==========================================

    carsSearch.addEventListener("input", renderCars);

    // ==========================================
    // INITIALIZATION
    // ==========================================

    async function initialize() {

        if (!sessionStorage.getItem("autocare.accessToken")) {
            window.location.href = "/login";
            return;
        }

        try {
            await loadUserPermissions();

            await reloadCars();

        } catch (error) {

            console.error("Cars puslapio klaida:", error);

            carsList.innerHTML = `
                <div class="cars-empty">
                    <h3>Nepavyko atidaryti automobilių</h3>
                    <p>${escapeHtml(error.message)}</p>
                </div>
            `;
        }
    }

    initialize();
});