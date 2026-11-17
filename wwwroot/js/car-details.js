document.addEventListener("DOMContentLoaded", () => {

    const page = document.getElementById("carDetailsPage");

    if (!page) return;

    const carId = page.dataset.carId;

    const loading = document.getElementById("carDetailsLoading");
    const errorContainer = document.getElementById("carDetailsError");
    const content = document.getElementById("carDetailsContent");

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

    function formatMoney(value) {
        return new Intl.NumberFormat("lt-LT", {
            style: "currency",
            currency: "EUR"
        }).format(Number(value) || 0);
    }

    function formatNumber(value) {
        return new Intl.NumberFormat("lt-LT").format(
            Number(value) || 0
        );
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

    async function apiGet(url, allowRefresh = true) {

        const accessToken =
            sessionStorage.getItem("autocare.accessToken");

        const headers = {};

        if (accessToken) {
            headers.Authorization = `Bearer ${accessToken}`;
        }

        const response = await fetch(url, {
            method: "GET",
            headers
        });

        if (response.status === 401 && allowRefresh) {

            const refreshed = await refreshAccessToken();

            if (refreshed) {
                return apiGet(url, false);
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

            let message = "Nepavyko gauti automobilio informacijos.";

            if (typeof data === "string") {
                message = data;
            } else if (data?.message || data?.Message) {
                message = data.message ?? data.Message;
            } else if (data?.title) {
                message = data.title;
            }

            throw new Error(message);
        }

        return data;
    }

    // ==========================================
    // RENDER CAR INFORMATION
    // ==========================================

    function renderCar(car, records) {

        const make = getValue(car, "make");
        const model = getValue(car, "model");

        document.getElementById("detailCarName").textContent =
            `${make} ${model}`;

        document.getElementById("detailCarPlate").textContent =
            getValue(car, "licensePlate") ?? "–";

        document.getElementById("detailCarYear").textContent =
            `${getValue(car, "year") ?? "–"} m.`;

        document.getElementById("detailCarMileage").textContent =
            `${formatNumber(getValue(car, "mileage"))} km`;

        document.getElementById("detailCarMake").textContent =
            make ?? "–";

        document.getElementById("detailCarModel").textContent =
            model ?? "–";

        document.getElementById("detailCarLicensePlate").textContent =
            getValue(car, "licensePlate") ?? "–";

        document.getElementById("detailCarVin").textContent =
            getValue(car, "vin") || "Nenurodytas";

        document.getElementById("detailRecordCount").textContent =
            formatNumber(records.length);

        let totalExpenses = 0;

        records.forEach(record => {

            const services =
                getValue(record, "services") ?? [];

            services.forEach(service => {

                totalExpenses +=
                    Number(getValue(service, "price")) || 0;

            });
        });

        document.getElementById("detailTotalExpenses").textContent =
            formatMoney(totalExpenses);

        document.getElementById("detailHistoryCount").textContent =
            `${records.length} įrašų`;
    }

    // ==========================================
    // RENDER HISTORY
    // ==========================================

    function renderHistory(records) {

        const container =
            document.getElementById("carMaintenanceHistory");

        if (records.length === 0) {

            container.innerHTML = `
                <div class="car-history-empty">

                    <h3>Priežiūros istorijos dar nėra</h3>

                    <p>
                        Šiam automobiliui kol kas nėra užregistruotų remonto
                        arba techninės priežiūros įrašų.
                    </p>

                </div>
            `;

            return;
        }

        container.innerHTML = records.map((record, index) => {

            const description = escapeHtml(
                getValue(record, "description") || "Priežiūros įrašas"
            );

            const date = formatDate(
                getValue(record, "date")
            );

            const mileage = formatNumber(
                getValue(record, "mileage")
            );

            const services =
                getValue(record, "services") ?? [];

            const total = services.reduce(
                (sum, service) =>
                    sum + (Number(getValue(service, "price")) || 0),
                0
            );

            const servicesHtml = services.length > 0
                ? `
                    <div class="car-history-services">

                        ${services.map(service => `
                            <div class="car-history-service">

                                <span>
                                    ${escapeHtml(getValue(service, "name"))}
                                </span>

                                <strong>
                                    ${formatMoney(getValue(service, "price"))}
                                </strong>

                            </div>
                        `).join("")}

                    </div>
                `
                : "";

            return `
                <article class="car-history-item">

                    <div class="car-history-timeline">

                        <span class="car-history-dot"></span>

                        ${index !== records.length - 1
                    ? '<span class="car-history-line"></span>'
                    : ''}

                    </div>

                    <div class="car-history-content">

                        <div class="car-history-header">

                            <div>
                                <h3>${description}</h3>

                                <span class="car-history-date">
                                    ${date}
                                </span>
                            </div>

                            <span class="car-history-total">
                                ${formatMoney(total)}
                            </span>

                        </div>

                        <p class="car-history-description">
                            ${description}
                        </p>

                        <div class="car-history-meta">

                            <span>Rida: ${mileage} km</span>

                            <span>Paslaugų: ${services.length}</span>

                        </div>

                        ${servicesHtml}

                    </div>

                </article>
            `;

        }).join("");
    }

    // ==========================================
    // INITIALIZATION
    // ==========================================

    async function initialize() {

        if (!sessionStorage.getItem("autocare.accessToken")) {
            window.location.href = "/login";
            return;
        }

        try {

            const response = await apiGet(
                `/api/cars/${carId}/history`
            );

            const data = await readResponse(response);

            const resultData = getValue(data, "data");

            const car = getValue(resultData, "car");

            const records =
                getValue(resultData, "maintenanceRecords") ?? [];

            if (!car) {
                throw new Error("Automobilio informacija nerasta.");
            }

            renderCar(car, records);

            renderHistory(records);

            loading.classList.add("d-none");
            content.classList.remove("d-none");

        } catch (error) {

            console.error("Automobilio informacijos klaida:", error);

            loading.classList.add("d-none");

            errorContainer.textContent = error.message;
            errorContainer.hidden = false;
        }
    }

    initialize();
});