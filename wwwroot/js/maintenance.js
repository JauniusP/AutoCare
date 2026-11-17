document.addEventListener("DOMContentLoaded", () => {

    const maintenanceList = document.getElementById("maintenanceList");
    const maintenanceCount = document.getElementById("maintenanceCount");
    const maintenanceCarFilter = document.getElementById("maintenanceCarFilter");
    const maintenanceMessage = document.getElementById("maintenanceMessage");

    const addButton = document.getElementById("addMaintenanceButton");
    const maintenanceForm = document.getElementById("maintenanceForm");
    const saveButton = document.getElementById("saveMaintenanceButton");

    const confirmDeleteButton =
        document.getElementById("confirmDeleteMaintenanceButton");

    const maintenanceModalElement =
        document.getElementById("maintenanceModal");

    const deleteModalElement =
        document.getElementById("deleteMaintenanceModal");

    if (!maintenanceList || !maintenanceForm) return;

    const maintenanceModal =
        new bootstrap.Modal(maintenanceModalElement);

    const deleteModal =
        new bootstrap.Modal(deleteModalElement);

    let cars = [];
    let allRecords = [];
    let selectedDeleteId = null;

    // ==========================================
    // HELPERS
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
        maintenanceMessage.textContent = message;
        maintenanceMessage.className =
            `maintenance-message ${type}`;

        window.scrollTo({
            top: 0,
            behavior: "smooth"
        });
    }

    function clearMessage() {
        maintenanceMessage.textContent = "";
        maintenanceMessage.className = "maintenance-message";
    }

    function formatDate(value) {
        if (!value) return "Data nenurodyta";

        const dateString = String(value).substring(0, 10);
        const parts = dateString.split("-");

        if (parts.length !== 3) return "Data nenurodyta";

        return `${parts[2]}.${parts[1]}.${parts[0]}`;
    }

    function formatMoney(value) {
        return new Intl.NumberFormat("lt-LT", {
            style: "currency",
            currency: "EUR"
        }).format(Number(value) || 0);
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
                message = Array.isArray(data.errors)
                    ? data.errors.join(" ")
                    : Object.values(data.errors).flat().join(" ");
            }

            throw new Error(message);
        }

        return data;
    }

    // ==========================================
    // LOAD CARS AND MAINTENANCE RECORDS
    // ==========================================

    async function loadAllCars() {

        const pageSize = 100;

        const firstResponse = await apiRequest(
            `/api/cars?page=1&pageSize=${pageSize}`
        );

        const firstData = await readResponse(firstResponse);

        const result = [
            ...(getValue(firstData, "items") ?? [])
        ];

        const totalPages = getValue(firstData, "totalPages") ?? 1;

        for (let page = 2; page <= totalPages; page++) {

            const response = await apiRequest(
                `/api/cars?page=${page}&pageSize=${pageSize}`
            );

            const data = await readResponse(response);

            result.push(...(getValue(data, "items") ?? []));
        }

        return result;
    }

    async function loadCarRecords(car) {

        const carId = getValue(car, "id");
        const pageSize = 100;

        const firstResponse = await apiRequest(
            `/api/cars/${carId}/maintenance-records?page=1&pageSize=${pageSize}`
        );

        const firstData = await readResponse(firstResponse);

        const result = (
            getValue(firstData, "items") ?? []
        ).map(record => ({
            car: car,
            record: record
        }));

        const totalPages = getValue(firstData, "totalPages") ?? 1;

        for (let page = 2; page <= totalPages; page++) {

            const response = await apiRequest(
                `/api/cars/${carId}/maintenance-records?page=${page}&pageSize=${pageSize}`
            );

            const data = await readResponse(response);

            const items = getValue(data, "items") ?? [];

            items.forEach(record => {
                result.push({
                    car: car,
                    record: record
                });
            });
        }

        return result;
    }

    async function loadAllRecords() {

        const results = await Promise.all(
            cars.map(car => loadCarRecords(car))
        );

        allRecords = results.flat();

        allRecords.sort((a, b) => {
            const dateA = new Date(
                getValue(a.record, "date")
            );

            const dateB = new Date(
                getValue(b.record, "date")
            );

            return dateB - dateA;
        });
    }

    // ==========================================
    // CAR FILTER
    // ==========================================

    function populateCarFilter() {

        const selectedFilterValue = maintenanceCarFilter.value;
        const selectedFormValue =
            document.getElementById("maintenanceCar").value;

        // Užpildome istorijos filtrą
        maintenanceCarFilter.innerHTML = `
        <option value="">Visi automobiliai</option>
    `;

        // Užpildome automobilio pasirinkimą modaliniame lange
        const maintenanceCarSelect =
            document.getElementById("maintenanceCar");

        maintenanceCarSelect.innerHTML = `
        <option value="">Pasirinkite automobilį</option>
    `;

        cars.forEach(car => {

            const id = getValue(car, "id");

            const name =
                `${getValue(car, "make")} ${getValue(car, "model")}`;

            const plate = getValue(car, "licensePlate");

            // Istorijos filtras
            const filterOption = document.createElement("option");

            filterOption.value = id;
            filterOption.textContent = `${name} (${plate})`;

            maintenanceCarFilter.appendChild(filterOption);

            // Modalinio lango pasirinkimas
            const formOption = document.createElement("option");

            formOption.value = id;
            formOption.textContent = `${name} (${plate})`;

            maintenanceCarSelect.appendChild(formOption);
        });

        maintenanceCarFilter.value = selectedFilterValue;
        maintenanceCarSelect.value = selectedFormValue;
    }

    // ==========================================
    // RENDER MAINTENANCE RECORDS
    // ==========================================

    function renderMaintenance() {

        const selectedCarId = maintenanceCarFilter.value;

        const filteredRecords = allRecords.filter(item => {

            if (!selectedCarId) return true;

            return String(getValue(item.car, "id")) === selectedCarId;
        });

        maintenanceCount.textContent =
            `Rodoma ${filteredRecords.length} iš ${allRecords.length} įrašų`;

        if (filteredRecords.length === 0) {

            maintenanceList.innerHTML = `
                <div class="maintenance-empty">

                    <div class="maintenance-empty-icon">
                        🔧
                    </div>

                    <h3>Priežiūros įrašų dar nėra</h3>

                    <p>
                        Pridėkite pirmąjį atliktų darbų įrašą.
                    </p>

                </div>
            `;

            return;
        }

        maintenanceList.innerHTML = filteredRecords.map(item => {

            const record = item.record;
            const car = item.car;

            const id = Number(getValue(record, "id"));

            const carId = getValue(car, "id");

            const carName = escapeHtml(
                `${getValue(car, "make")} ${getValue(car, "model")}`
            );

            const description = escapeHtml(
                getValue(record, "description")
            );

            const date = formatDate(
                getValue(record, "date")
            );

            const mileage = new Intl.NumberFormat("lt-LT").format(
                Number(getValue(record, "mileage")) || 0
            );

            const services =
                getValue(record, "services") ?? [];

            const totalPrice = services.reduce(
                (sum, service) => {
                    return sum + (
                        Number(getValue(service, "price")) || 0
                    );
                },
                0
            );

            const servicesHtml = services.length > 0
                ? `
                    <div class="maintenance-card-services">

                        ${services.map(service => `
                            <span class="maintenance-service-tag">
                                ${escapeHtml(getValue(service, "name"))}
                            </span>
                        `).join("")}

                    </div>
                `
                : "";

            return `
                <article class="maintenance-card">

                    <div class="maintenance-card-icon">

                        <svg viewBox="0 0 24 24"
                             fill="none"
                             stroke="currentColor"
                             stroke-width="1.8">

                            <rect x="3" y="4" width="18" height="17" rx="2"/>
                            <path d="M16 2V6M8 2V6M3 10H21"/>

                        </svg>

                    </div>

                    <div class="maintenance-card-content">

                        <div class="maintenance-card-header">

                            <div>
                                <h3>${description}</h3>

                                <span class="maintenance-card-car">
                                    ${carName}
                                </span>
                            </div>

                            <div class="maintenance-card-price">
                                ${formatMoney(totalPrice)}
                            </div>

                        </div>

                        <p class="maintenance-card-description">
                            ${description}
                        </p>

                        <div class="maintenance-card-details">

                            <span>📅 ${date}</span>
                            <span>🚗 ${mileage} km</span>
                            <span>Paslaugų: ${services.length}</span>

                        </div>

                        ${servicesHtml}

                        <div class="maintenance-card-actions">

                            <button type="button"
                                    class="maintenance-action-button"
                                    data-action="edit"
                                    data-id="${id}">
                                ✎ Redaguoti
                            </button>

                            <button type="button"
                                    class="maintenance-action-button delete"
                                    data-action="delete"
                                    data-id="${id}">
                                🗑 Ištrinti
                            </button>

                        </div>

                    </div>

                </article>
            `;

        }).join("");
    }

    async function reloadRecords() {

        maintenanceList.innerHTML = `
            <div class="maintenance-loading">
                <span class="loading-spinner"></span>
                Kraunama priežiūros istorija...
            </div>
        `;

        try {

            await loadAllRecords();
            renderMaintenance();

        } catch (error) {

            console.error("Priežiūros istorijos klaida:", error);

            maintenanceList.innerHTML = `
                <div class="maintenance-empty">
                    <h3>Nepavyko įkelti priežiūros istorijos</h3>
                    <p>${escapeHtml(error.message)}</p>
                </div>
            `;

            maintenanceCount.textContent = "";
        }
    }

    // ==========================================
    // ADD MAINTENANCE
    // ==========================================

    function openCreateModal() {

        clearMessage();

        maintenanceForm.reset();

        document.getElementById("maintenanceId").value = "";

        document.getElementById("maintenanceModalTitle").textContent =
            "Pridėti priežiūros įrašą";

        saveButton.textContent = "Pridėti įrašą";

        maintenanceModal.show();
    }

    addButton.addEventListener("click", () => {

        if (cars.length === 0) {
            showMessage(
                "Pirmiausia turite užregistruoti automobilį.",
                "error"
            );

            return;
        }

        openCreateModal();
    });

    // ==========================================
    // EDIT MAINTENANCE
    // ==========================================

    function openEditModal(item) {

        clearMessage();

        const record = item.record;
        const car = item.car;

        maintenanceForm.reset();

        document.getElementById("maintenanceId").value =
            getValue(record, "id");

        document.getElementById("maintenanceCar").value =
            getValue(car, "id");

        document.getElementById("maintenanceDate").value =
            String(getValue(record, "date") ?? "").substring(0, 10);

        document.getElementById("maintenanceMileage").value =
            getValue(record, "mileage");

        document.getElementById("maintenanceDescription").value =
            getValue(record, "description") ?? "";

        document.getElementById("maintenanceModalTitle").textContent =
            "Redaguoti priežiūros įrašą";

        saveButton.textContent = "Išsaugoti pakeitimus";

        maintenanceModal.show();
    }

    // ==========================================
    // DELETE MAINTENANCE
    // ==========================================

    function openDeleteModal(item) {

        selectedDeleteId = Number(
            getValue(item.record, "id")
        );

        deleteModal.show();
    }

    maintenanceList.addEventListener("click", event => {

        const button = event.target.closest("[data-action]");

        if (!button) return;

        const id = Number(button.dataset.id);

        const item = allRecords.find(
            x => Number(getValue(x.record, "id")) === id
        );

        if (!item) return;

        if (button.dataset.action === "edit") {
            openEditModal(item);
        }

        if (button.dataset.action === "delete") {
            openDeleteModal(item);
        }
    });

    // ==========================================
    // SAVE MAINTENANCE
    // ==========================================

    maintenanceForm.addEventListener("submit", async event => {

        event.preventDefault();

        if (!maintenanceForm.reportValidity()) return;

        const maintenanceId =
            document.getElementById("maintenanceId").value;

        const carId =
            Number(document.getElementById("maintenanceCar").value);

        const date =
            document.getElementById("maintenanceDate").value;

        const mileage =
            Number(document.getElementById("maintenanceMileage").value);

        const description =
            document.getElementById("maintenanceDescription").value.trim();

        const isEditing = Boolean(maintenanceId);

        // Update DTO naudoja DateOnly, o Create DTO – DateTime.
        const body = isEditing
            ? {
                carId: carId,
                date: date,
                mileage: mileage,
                description: description
            }
            : {
                date: `${date}T12:00:00`,
                mileage: mileage,
                description: description
            };

        const originalButtonText = saveButton.textContent;

        saveButton.disabled = true;
        saveButton.textContent = "Išsaugoma...";

        try {

            const url = isEditing
                ? `/api/maintenance-records/${maintenanceId}`
                : `/api/cars/${carId}/maintenance-records`;

            const method = isEditing ? "PUT" : "POST";

            const response = await apiRequest(url, {
                method: method,
                body: JSON.stringify(body)
            });

            await readResponse(response);

            maintenanceModal.hide();

            showMessage(
                isEditing
                    ? "Priežiūros įrašas sėkmingai atnaujintas."
                    : "Priežiūros įrašas sėkmingai pridėtas."
            );

            // Atnaujiname duomenis
            await reloadRecords();

        } catch (error) {

            console.error("Priežiūros įrašo išsaugojimo klaida:", error);

            showMessage(error.message, "error");

        } finally {

            saveButton.disabled = false;
            saveButton.textContent = originalButtonText;
        }
    });

    // ==========================================
    // CONFIRM DELETE
    // ==========================================

    confirmDeleteButton.addEventListener("click", async () => {

        if (!selectedDeleteId) return;

        confirmDeleteButton.disabled = true;
        confirmDeleteButton.textContent = "Trinama...";

        try {

            const response = await apiRequest(
                `/api/maintenance-records/${selectedDeleteId}`,
                {
                    method: "DELETE"
                }
            );

            await readResponse(response);

            deleteModal.hide();

            selectedDeleteId = null;

            showMessage("Priežiūros įrašas sėkmingai ištrintas.");

            await reloadRecords();

        } catch (error) {

            console.error("Priežiūros įrašo ištrynimo klaida:", error);

            deleteModal.hide();

            showMessage(error.message, "error");

        } finally {

            confirmDeleteButton.disabled = false;
            confirmDeleteButton.textContent = "Ištrinti";
        }
    });

    // ==========================================
    // FILTER
    // ==========================================

    maintenanceCarFilter.addEventListener("change", renderMaintenance);

    // ==========================================
    // INITIALIZATION
    // ==========================================

    async function initialize() {

        if (!sessionStorage.getItem("autocare.accessToken")) {
            window.location.href = "/login";
            return;
        }

        try {

            cars = await loadAllCars();

            populateCarFilter();

            if (cars.length === 0) {
                addButton.disabled = true;
            }

            await reloadRecords();

        } catch (error) {

            console.error("Puslapio inicijavimo klaida:", error);

            maintenanceList.innerHTML = `
                <div class="maintenance-empty">
                    <h3>Nepavyko atidaryti priežiūros istorijos</h3>
                    <p>${escapeHtml(error.message)}</p>
                </div>
            `;
        }
    }

    initialize();
});