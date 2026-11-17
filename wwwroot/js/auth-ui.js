document.addEventListener("DOMContentLoaded", () => {

    const loginNavItem = document.getElementById("loginNavItem");
    const logoutNavItem = document.getElementById("logoutNavItem");
    const logoutButton = document.getElementById("logoutButton");

    if (!loginNavItem || !logoutNavItem || !logoutButton) {
        return;
    }

    // Tikriname, ar naršyklės sesijoje yra tokenai
    function isLoggedIn() {
        return Boolean(
            sessionStorage.getItem("autocare.accessToken") ||
            sessionStorage.getItem("autocare.refreshToken")
        );
    }

    // Atnaujiname navigaciją
    function updateNavigation() {
        const loggedIn = isLoggedIn();

        loginNavItem.classList.toggle("d-none", loggedIn);
        logoutNavItem.classList.toggle("d-none", !loggedIn);
    }

    // Išvalome sesijos duomenis
    function clearSession() {
        sessionStorage.removeItem("autocare.accessToken");
        sessionStorage.removeItem("autocare.refreshToken");
        sessionStorage.removeItem("autocare.accessTokenExpiresAt");
        sessionStorage.removeItem("autocare.refreshTokenExpiresAt");
    }

    // Atnaujiname Access Token, jeigu jis nebegalioja
    async function refreshToken() {
        const currentRefreshToken =
            sessionStorage.getItem("autocare.refreshToken");

        if (!currentRefreshToken) {
            return null;
        }

        const response = await fetch("/api/auth/refresh", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                refreshToken: currentRefreshToken
            })
        });

        if (!response.ok) {
            return null;
        }

        const data = await response.json();

        const accessToken = data.accessToken ?? data.AccessToken;
        const newRefreshToken = data.refreshToken ?? data.RefreshToken;

        if (!accessToken || !newRefreshToken) {
            return null;
        }

        sessionStorage.setItem("autocare.accessToken", accessToken);
        sessionStorage.setItem("autocare.refreshToken", newRefreshToken);

        sessionStorage.setItem(
            "autocare.accessTokenExpiresAt",
            data.accessTokenExpiresAt ?? data.AccessTokenExpiresAt ?? ""
        );

        sessionStorage.setItem(
            "autocare.refreshTokenExpiresAt",
            data.refreshTokenExpiresAt ?? data.RefreshTokenExpiresAt ?? ""
        );

        return accessToken;
    }

    // Atsijungimo API užklausa
    async function sendLogout(accessToken) {
        return fetch("/api/auth/logout", {
            method: "POST",
            headers: {
                Authorization: `Bearer ${accessToken}`
            }
        });
    }

    // Atsijungimas
    logoutButton.addEventListener("click", async () => {

        const originalContent = logoutButton.innerHTML;

        logoutButton.disabled = true;
        logoutButton.textContent = "Atsijungiama...";

        try {
            let accessToken =
                sessionStorage.getItem("autocare.accessToken");

            // Jeigu Access Token nėra, bandome jį gauti per Refresh Token
            if (!accessToken) {
                accessToken = await refreshToken();
            }

            if (!accessToken) {
                // Nebėra galiojančios sesijos
                clearSession();
                window.location.href = "/login";
                return;
            }

            let response = await sendLogout(accessToken);

            // Jeigu Access Token nebegalioja, atnaujiname ir bandome dar kartą
            if (response.status === 401) {
                const newAccessToken = await refreshToken();

                if (!newAccessToken) {
                    clearSession();
                    window.location.href = "/login";
                    return;
                }

                response = await sendLogout(newAccessToken);
            }

            if (!response.ok) {
                throw new Error(
                    `Atsijungti nepavyko. Serverio atsakymas: ${response.status}`
                );
            }

            // Sėkmingas atsijungimas
            clearSession();

            window.location.href = "/login";

        } catch (error) {
            console.error("Atsijungimo klaida:", error);

            logoutButton.textContent = "Nepavyko atsijungti";

            setTimeout(() => {
                logoutButton.innerHTML = originalContent;
                logoutButton.disabled = false;
            }, 2500);
        }
    });

    // Pradinė navigacijos būsena
    updateNavigation();
});