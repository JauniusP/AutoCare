document.addEventListener("DOMContentLoaded", () => {

    const totalCarsElement = document.getElementById("totalCars");
    const totalRecordsElement = document.getElementById("totalRecords");
    const totalExpensesElement = document.getElementById("totalExpenses");
    const totalServicesElement = document.getElementById("totalServices");

    const carsContainer = document.getElementById("dashboardCars");
    const maintenanceContainer = document.getElementById("dashboardMaintenance");

    // Palaiko ir camelCase, ir PascalCase JSON atsakymus
    function getValue(object, property) {
        if (!object) return undefined;

        const pascalProperty =
            property.charAt(0).toUpperCase() + property.slice(1);

        return object[property] ?? object[pascalProperty];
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

    function showError(container, message) {
        container.innerHTML = `
            <div class="dashboard-state dashboard-error">
                <strong>Nepavyko įkelti duomenų</strong>
                <p>${escapeHtml(message)}</p>
            </div>
        `;
    }

    // Atnaujiname Access Token
    async function refreshAccessToken() {
        const refreshToken =
            sessionStorage.getItem("autocare.refreshToken");

        if (!refreshToken) {
            return false;
        }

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

            if (!response.ok) {
                return false;
            }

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

    // API GET užklausa su automatinio tokeno atnaujinimo galimybe
    async function apiGet(url, canRefresh = true) {
        const accessToken =
            sessionStorage.getItem("autocare.accessToken");

        const headers = {};

        if (accessToken) {
            headers.Authorization = `Bearer ${accessToken}`;
        }

        const response = await fetch(url, {
            method: "GET",
            headers: headers
        });

        if (response.status === 401 && canRefresh) {
            const refreshed = await refreshAccessToken();

            if (refreshed) {
                return apiGet(url, false);
            }
        }

        return response;
    }

    async function readResponse(response) {
        const data = await response.json().catch(() => ({}));

        if (!response.ok) {
            const message =
                getValue(data, "message") ??
                getValue(data, "title") ??
                "Nepavyko gauti duomenų iš serverio.";

            throw new Error(message);
        }

        return data;
    }

    // Gauname visus naudotojo automobilius.
    // API leidžia viename puslapyje gauti iki 100 įrašų.
    async function loadAllCars() {
        const pageSize = 100;

        const firstResponse = await apiGet(
            `/api/cars?page=1&pageSize=${pageSize}`
        );

        const firstData = await readResponse(firstResponse);

        const cars = [...(getValue(firstData, "items") ?? [])];

        const totalPages = getValue(firstData, "totalPages") ?? 1;

        for (let page = 2; page <= totalPages; page++) {
            const response = await apiGet(
                `/api/cars?page=${page}&pageSize=${pageSize}`
            );

            const data = await readResponse(response);

            cars.push(...(getValue(data, "items") ?? []));
        }

        return cars;
    }

    function formatNumber(value) {
        return new Intl.NumberFormat("lt-LT").format(
            Number(value) || 0
        );
    }

    function formatMoney(value) {
        return new Intl.NumberFormat("lt-LT", {
            style: "currency",
            currency: "EUR"
        }).format(Number(value) || 0);
    }

    function formatDate(value) {
        if (!value) return "Data nenurodyta";

        const date = new Date(value);

        if (Number.isNaN(date.getTime())) {
            return "Data nenurodyta";
        }

        return date.toLocaleDateString("lt-LT");
    }

    // Atvaizduojame automobilius
    function renderCars(cars) {
        if (cars.length === 0) {
            carsContainer.innerHTML = `
                <div class="dashboard-state">
                    <h3>Dar neturite automobilių</h3>
                    <p>Pridėkite pirmąjį automobilį ir pradėkite jo priežiūros istoriją.</p>
                    <a href="/cars" class="dashboard-action">
                        Pridėti automobilį →
                    </a>
                </div>
            `;

            return;
        }

        carsContainer.innerHTML = cars.map(car => {
            const make = escapeHtml(getValue(car, "make"));
            const model = escapeHtml(getValue(car, "model"));
            const year = escapeHtml(getValue(car, "year"));
            const plate = escapeHtml(getValue(car, "licensePlate"));
            const mileage = formatNumber(getValue(car, "mileage"));

            return `
                <article class="dashboard-car-card">

                    <div class="dashboard-car-icon">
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

                    <div class="dashboard-car-information">

                        <h3>${make} ${model}</h3>

                        <span class="dashboard-car-plate">
                            ${plate}
                        </span>

                        <div class="dashboard-car-details">
                            <span>${year} m.</span>
                            <span>${mileage} km</span>
                        </div>

                    </div>

                </article>
            `;
        }).join("");
    }

    // Surenkame visus priežiūros įrašus iš automobilių
    function collectMaintenanceRecords(cars) {
        const records = [];

        cars.forEach(car => {
            const carRecords =
                getValue(car, "maintenanceRecords") ?? [];

            carRecords.forEach(record => {
                records.push({
                    car: car,
                    record: record
                });
            });
        });

        records.sort((a, b) => {
            const dateA = new Date(getValue(a.record, "date") || 0);
            const dateB = new Date(getValue(b.record, "date") || 0);

            return dateB - dateA;
        });

        return records;
    }

    // Atvaizduojame naujausius priežiūros įrašus
    function renderMaintenance(records) {
        if (records.length === 0) {
            maintenanceContainer.innerHTML = `
                <div class="dashboard-state">
                    <h3>Priežiūros įrašų dar nėra</h3>
                    <p>Atliktus remonto ir priežiūros darbus galėsite matyti čia.</p>
                </div>
            `;

            return;
        }

        const latestRecords = records.slice(0, 5);

        maintenanceContainer.innerHTML = `
            <div class="dashboard-maintenance-list">

                ${latestRecords.map(item => {
            const carName = escapeHtml(
                `${getValue(item.car, "make")} ${getValue(item.car, "model")}`
            );

            const description = escapeHtml(
                getValue(item.record, "description") ||
                "Priežiūros įrašas"
            );

            const date = formatDate(
                getValue(item.record, "date")
            );

            const services =
                getValue(item.record, "services") ?? [];

            const serviceTotal = services.reduce(
                (sum, service) =>
                    sum + (Number(getValue(service, "price")) || 0),
                0
            );

            return `
                        <article class="dashboard-maintenance-item">

                            <div class="maintenance-date-icon">
                                <svg viewBox="0 0 24 24"
                                     fill="none"
                                     stroke="currentColor"
                                     stroke-width="1.8">

                                    <rect x="3" y="4" width="18" height="17" rx="2"/>
                                    <path d="M16 2V6M8 2V6M3 10H21"/>

                                </svg>
                            </div>

                            <div class="maintenance-information">

                                <h3>${description}</h3>

                                <span>${carName}</span>

                                <small>${date}</small>

                            </div>

                            <div class="maintenance-price">
                                ${formatMoney(serviceTotal)}
                            </div>

                        </article>
                    `;
        }).join("")}

            </div>
        `;
    }

    function showGuestState() {
        totalCarsElement.textContent = "—";
        totalRecordsElement.textContent = "—";
        totalExpensesElement.textContent = "— €";
        totalServicesElement.textContent = "—";

        const guestMessage = `
            <div class="dashboard-state">
                <h3>Prisijunkite prie AutoCare</h3>
                <p>Prisijungę galėsite matyti savo automobilius ir jų priežiūros istoriją.</p>
                <a href="/login" class="dashboard-action">
                    Prisijungti →
                </a>
            </div>
        `;

        carsContainer.innerHTML = guestMessage;
        maintenanceContainer.innerHTML = guestMessage;
    }

    async function initializeDashboard() {
        const accessToken =
            sessionStorage.getItem("autocare.accessToken");

        if (!accessToken) {
            showGuestState();
            return;
        }

        try {
            const cars = await loadAllCars();

            const records = collectMaintenanceRecords(cars);

            const totalServices = records.reduce(
                (sum, item) => {
                    const services =
                        getValue(item.record, "services") ?? [];

                    return sum + services.length;
                },
                0
            );

            const totalExpenses = records.reduce(
                (sum, item) => {
                    const services =
                        getValue(item.record, "services") ?? [];

                    return sum + services.reduce(
                        (serviceSum, service) =>
                            serviceSum +
                            (Number(getValue(service, "price")) || 0),
                        0
                    );
                },
                0
            );

            // Statistikos atnaujinimas
            totalCarsElement.textContent = formatNumber(cars.length);
            totalRecordsElement.textContent = formatNumber(records.length);
            totalServicesElement.textContent = formatNumber(totalServices);
            totalExpensesElement.textContent = formatMoney(totalExpenses);

            // Turinys
            renderCars(cars);
            renderMaintenance(records);

        } catch (error) {
            console.error("Dashboard klaida:", error);

            const message = error.message ||
                "Nepavyko gauti duomenų.";

            if (!sessionStorage.getItem("autocare.accessToken")) {
                showGuestState();
            } else {
                showError(carsContainer, message);
                showError(maintenanceContainer, message);
            }
        }
    }

    initializeDashboard();
});