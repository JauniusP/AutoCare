document.addEventListener("DOMContentLoaded", () => {

    const servicesList = document.getElementById("servicesList");
    const servicesCount = document.getElementById("servicesCount");
    const servicesSearch = document.getElementById("servicesSearch");
    const recordFilter = document.getElementById("servicesRecordFilter");
    const servicesMessage = document.getElementById("servicesMessage");

    const addButton = document.getElementById("addServiceButton");
    const serviceForm = document.getElementById("serviceForm");
    const saveButton = document.getElementById("saveServiceButton");

    const confirmDeleteButton =
        document.getElementById("confirmDeleteServiceButton");

    if (!servicesList || !serviceForm) return;

    const serviceModal = new bootstrap.Modal(
        document.getElementById("serviceModal")
    );

    const deleteModal = new bootstrap.Modal(
        document.getElementById("deleteServiceModal")
    );

    let cars = [];
    let maintenanceRecords = [];
    let allServices = [];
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
        servicesMessage.textContent = message;
        servicesMessage.className = `services-message ${type}`;

        window.scrollTo({
            top: 0,
            behavior: "smooth"
        });
    }

    function clearMessage() {
        servicesMessage.textContent = "";
        servicesMessage.className = "services-message";
    }

    function formatMoney(value) {
        return new Intl.NumberFormat("lt-LT", {
            style: "currency",
            currency: "EUR"
        }).format(Number(value) || 0);
    }

    function formatDate(value) {
        if (!value) return "Data nenurodyta";

        const date = String(value).substring(0, 10);
        const parts = date.split("-");

        if (parts.length !== 3) {
            return "Data nenurodyta";
        }

        return `${parts[2]}.${parts[1]}.${parts[0]}`;
    }

    function clearSession() {
        sessionStorage.removeItem("autocare.accessToken");
        sessionStorage.removeItem("autocare.refreshToken");
        sessionStorage.removeItem("autocare.accessTokenExpiresAt");
        sessionStorage.removeItem("autocare.refreshTokenExpiresAt");
    }

    // ==========================================
    // TOKEN REFRESH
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

            const accessToken = getValue(data, "accessToken");
            const newRefreshToken = getValue(data, "refreshToken");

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
            headers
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

        const totalPages =
            getValue(firstData, "totalPages") ?? 1;

        for (let page = 2; page <= totalPages; page++) {

            const response = await apiRequest(
                `/api/cars?page=${page}&pageSize=${pageSize}`
            );

            const data = await readResponse(response);

            result.push(...(getValue(data, "items") ?? []));
        }

        return result;
    }

    function collectMaintenanceRecords() {

        maintenanceRecords = [];

        cars.forEach(car => {

            const records =
                getValue(car, "maintenanceRecords") ?? [];

            records.forEach(record => {

                maintenanceRecords.push({
                    record: record,
                    car: car
                });

            });

        });
    }

    // ==========================================
    // LOAD SERVICES
    // ==========================================

    async function loadAllServices() {

        const pageSize = 100;

        const firstResponse = await apiRequest(
            `/api/services?page=1&pageSize=${pageSize}`
        );

        const firstData = await readResponse(firstResponse);

        const result = [
            ...(getValue(firstData, "items") ?? [])
        ];

        const totalPages =
            getValue(firstData, "totalPages") ?? 1;

        for (let page = 2; page <= totalPages; page++) {

            const response = await apiRequest(
                `/api/services?page=${page}&pageSize=${pageSize}`
            );

            const data = await readResponse(response);

            result.push(...(getValue(data, "items") ?? []));
        }

        return result;
    }

    // ==========================================
    // POPULATE MAINTENANCE RECORD SELECTS
    // ==========================================

    function populateRecordSelects() {

        const selectedFilterValue = recordFilter.value;

        const formSelect =
            document.getElementById("serviceMaintenanceRecord");

        recordFilter.innerHTML = `
            <option value="">Visi priežiūros įrašai</option>
        `;

        formSelect.innerHTML = `
            <option value="">Pasirinkite priežiūros įrašą</option>
        `;

        maintenanceRecords.forEach(item => {

            const record = item.record;
            const car = item.car;

            const id = getValue(record, "id");

            const carName =
                `${getValue(car, "make")} ${getValue(car, "model")}`;

            const plate = getValue(car, "licensePlate");

            const date = formatDate(getValue(record, "date"));

            const label =
                `${carName} (${plate}) – ${date} – ID: ${id}`;

            const filterOption = document.createElement("option");

            filterOption.value = id;
            filterOption.textContent = label;

            recordFilter.appendChild(filterOption);

            const formOption = document.createElement("option");

            formOption.value = id;
            formOption.textContent = label;

            formSelect.appendChild(formOption);
        });

        recordFilter.value = selectedFilterValue;
    }

    // ==========================================
    // RENDER SERVICES
    // ==========================================

    function renderServices() {

        const search = servicesSearch.value.trim().toLowerCase();
        const selectedRecordId = recordFilter.value;

        const filteredServices = allServices.filter(service => {

            const name = String(
                getValue(service, "name") ?? ""
            ).toLowerCase();

            const description = String(
                getValue(service, "description") ?? ""
            ).toLowerCase();

            const recordId = String(
                getValue(service, "maintenanceRecordId")
            );

            const matchesSearch =
                name.includes(search) ||
                description.includes(search);

            const matchesRecord =
                !selectedRecordId ||
                recordId === selectedRecordId;

            return matchesSearch && matchesRecord;
        });

        servicesCount.textContent =
            `Rodoma ${filteredServices.length} iš ${allServices.length} paslaugų`;

        if (filteredServices.length === 0) {

            servicesList.innerHTML = `
                <div class="services-empty">

                    <div class="services-empty-icon">
                        🔧
                    </div>

                    <h3>
                        ${allServices.length === 0
                    ? "Paslaugų dar nėra"
                    : "Paslaugų nerasta"}
                    </h3>

                    <p>
                        ${allServices.length === 0
                    ? "Pridėkite pirmąją atliktą paslaugą."
                    : "Pabandykite pakeisti paieškos frazę arba filtrą."}
                    </p>

                </div>
            `;

            return;
        }

        servicesList.innerHTML = filteredServices.map(service => {

            const id = Number(getValue(service, "id"));

            const recordId =
                getValue(service, "maintenanceRecordId");

            const name = escapeHtml(getValue(service, "name"));

            const description = escapeHtml(
                getValue(service, "description") || "Aprašymas nepateiktas."
            );

            const price = formatMoney(
                getValue(service, "price")
            );

            const associatedRecord = maintenanceRecords.find(
                item => Number(getValue(item.record, "id")) === Number(recordId)
            );

            let carName = "Automobilis";

            let plate = "";

            let recordDate = "";

            if (associatedRecord) {

                carName =
                    `${getValue(associatedRecord.car, "make")} ${getValue(associatedRecord.car, "model")}`;

                plate = getValue(
                    associatedRecord.car,
                    "licensePlate"
                );

                recordDate = formatDate(
                    getValue(associatedRecord.record, "date")
                );

            } else {

                const summary =
                    getValue(service, "maintenanceRecord");

                if (summary) {
                    recordDate = formatDate(getValue(summary, "date"));
                }
            }

            return `
                <article class="service-card">

                    <div class="service-card-main">

                        <div class="service-card-icon">

                            <svg viewBox="0 0 24 24"
                                 fill="none"
                                 stroke="currentColor"
                                 stroke-width="1.8">

                                <path d="M12 3L14.5 8.5L20 11L14.5 13.5L12 19L9.5 13.5L4 11L9.5 8.5L12 3Z"/>
                                <path d="M19 16V21M16.5 18.5H21.5"/>

                            </svg>

                        </div>

                        <div class="service-card-info">

                            <h3>${name}</h3>

                            <span class="service-card-car">
                                ${escapeHtml(carName)}
                                ${plate ? `(${escapeHtml(plate)})` : ""}
                            </span>

                        </div>

                    </div>

                    <div class="service-card-price">
                        ${price}
                    </div>

                    <p class="service-card-description">
                        ${description}
                    </p>

                    <div class="service-card-details">

                        <span>Priežiūros įrašas #${recordId}</span>

                        ${recordDate ? `<span>${recordDate}</span>` : ""}

                    </div>

                    <div class="service-card-actions">

                        <button type="button"
                                class="service-action-button"
                                data-action="edit"
                                data-id="${id}">
                            ✎ Redaguoti
                        </button>

                        <button type="button"
                                class="service-action-button delete"
                                data-action="delete"
                                data-id="${id}">
                            🗑 Ištrinti
                        </button>

                    </div>

                </article>
            `;

        }).join("");
    }

    // ==========================================
    // ADD SERVICE
    // ==========================================

    function openCreateModal() {

        clearMessage();

        serviceForm.reset();

        document.getElementById("serviceId").value = "";

        document.getElementById("serviceModalTitle").textContent =
            "Pridėti paslaugą";

        saveButton.textContent = "Pridėti paslaugą";

        serviceModal.show();
    }

    addButton.addEventListener("click", () => {

        if (maintenanceRecords.length === 0) {

            showMessage(
                "Pirmiausia turite sukurti automobilio priežiūros įrašą.",
                "error"
            );

            return;
        }

        openCreateModal();
    });

    // ==========================================
    // EDIT SERVICE
    // ==========================================

    function openEditModal(service) {

        clearMessage();

        const serviceId = getValue(service, "id");

        const recordId = getValue(
            service,
            "maintenanceRecordId"
        );

        serviceForm.reset();

        document.getElementById("serviceId").value = serviceId;

        document.getElementById("serviceMaintenanceRecord").value =
            recordId;

        document.getElementById("serviceName").value =
            getValue(service, "name") ?? "";

        document.getElementById("serviceDescription").value =
            getValue(service, "description") ?? "";

        document.getElementById("servicePrice").value =
            getValue(service, "price") ?? 0;

        document.getElementById("serviceModalTitle").textContent =
            "Redaguoti paslaugą";

        saveButton.textContent = "Išsaugoti pakeitimus";

        serviceModal.show();
    }

    // ==========================================
    // DELETE SERVICE
    // ==========================================

    function openDeleteModal(service) {

        selectedDeleteId = Number(
            getValue(service, "id")
        );

        const name = getValue(service, "name");

        document.getElementById("deleteServiceDescription").textContent =
            `Ar tikrai norite ištrinti paslaugą „${name}“? Šis veiksmas negalės būti atšauktas.`;

        deleteModal.show();
    }

    servicesList.addEventListener("click", event => {

        const button = event.target.closest("[data-action]");

        if (!button) return;

        const id = Number(button.dataset.id);

        const service = allServices.find(
            item => Number(getValue(item, "id")) === id
        );

        if (!service) return;

        if (button.dataset.action === "edit") {
            openEditModal(service);
        }

        if (button.dataset.action === "delete") {
            openDeleteModal(service);
        }
    });

    // ==========================================
    // SAVE SERVICE
    // ==========================================

    serviceForm.addEventListener("submit", async event => {

        event.preventDefault();

        if (!serviceForm.reportValidity()) return;

        const serviceId =
            document.getElementById("serviceId").value;

        const maintenanceRecordId = Number(
            document.getElementById("serviceMaintenanceRecord").value
        );

        const name =
            document.getElementById("serviceName").value.trim();

        const description =
            document.getElementById("serviceDescription").value.trim();

        const price =
            Number(document.getElementById("servicePrice").value);

        if (!maintenanceRecordId || !name) {
            showMessage(
                "Pasirinkite priežiūros įrašą ir įveskite paslaugos pavadinimą.",
                "error"
            );

            return;
        }

        if (!Number.isFinite(price) || price < 0 || price > 1000000) {
            showMessage(
                "Kaina turi būti nuo 0 iki 1 000 000 €.",
                "error"
            );

            return;
        }

        const body = {
            maintenanceRecordId: maintenanceRecordId,
            name: name,
            description: description || null,
            price: price
        };

        const isEditing = Boolean(serviceId);

        const originalButtonText = saveButton.textContent;

        saveButton.disabled = true;
        saveButton.textContent = "Išsaugoma...";

        try {

            const url = isEditing
                ? `/api/services/${serviceId}`
                : "/api/services";

            const method = isEditing ? "PUT" : "POST";

            const response = await apiRequest(url, {
                method: method,
                body: JSON.stringify(body)
            });

            await readResponse(response);

            serviceModal.hide();

            showMessage(
                isEditing
                    ? "Paslauga sėkmingai atnaujinta."
                    : "Paslauga sėkmingai pridėta."
            );

            await reloadServices();

        } catch (error) {

            console.error("Paslaugos išsaugojimo klaida:", error);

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
                `/api/services/${selectedDeleteId}`,
                {
                    method: "DELETE"
                }
            );

            await readResponse(response);

            deleteModal.hide();

            selectedDeleteId = null;

            showMessage("Paslauga sėkmingai ištrinta.");

            await reloadServices();

        } catch (error) {

            console.error("Paslaugos ištrynimo klaida:", error);

            deleteModal.hide();

            showMessage(error.message, "error");

        } finally {

            confirmDeleteButton.disabled = false;
            confirmDeleteButton.textContent = "Ištrinti";
        }
    });

    // ==========================================
    // RELOAD
    // ==========================================

    async function reloadServices() {

        servicesList.innerHTML = `
            <div class="services-loading">
                <span class="loading-spinner"></span>
                Kraunamos paslaugos...
            </div>
        `;

        try {

            allServices = await loadAllServices();

            renderServices();

        } catch (error) {

            console.error("Paslaugų įkėlimo klaida:", error);

            servicesList.innerHTML = `
                <div class="services-empty">
                    <h3>Nepavyko įkelti paslaugų</h3>
                    <p>${escapeHtml(error.message)}</p>
                </div>
            `;

            servicesCount.textContent = "";
        }
    }

    // ==========================================
    // FILTERS
    // ==========================================

    servicesSearch.addEventListener("input", renderServices);

    recordFilter.addEventListener("change", renderServices);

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

            collectMaintenanceRecords();

            populateRecordSelects();

            allServices = await loadAllServices();

            renderServices();

            if (maintenanceRecords.length === 0) {
                addButton.disabled = true;
            }

        } catch (error) {

            console.error("Paslaugų puslapio inicijavimo klaida:", error);

            servicesList.innerHTML = `
                <div class="services-empty">
                    <h3>Nepavyko atidaryti paslaugų puslapio</h3>
                    <p>${escapeHtml(error.message)}</p>
                </div>
            `;
        }
    }

    initialize();
});