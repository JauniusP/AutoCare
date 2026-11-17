document.addEventListener("DOMContentLoaded", () => {
    const loginForm = document.getElementById("loginForm");
    const passwordInput = document.getElementById("password");
    const togglePassword = document.getElementById("togglePassword");
    const loginMessage = document.getElementById("loginMessage");

    if (!loginForm) {
        console.error("Nerasta loginForm forma.");
        return;
    }

    // Slaptažodžio rodymas / slėpimas
    togglePassword?.addEventListener("click", () => {
        const isPassword = passwordInput.type === "password";

        passwordInput.type = isPassword ? "text" : "password";

        togglePassword.setAttribute(
            "aria-label",
            isPassword ? "Slėpti slaptažodį" : "Rodyti slaptažodį"
        );
    });

    // Pranešimų atvaizdavimas
    function showMessage(message, type = "error") {
        loginMessage.textContent = message;
        loginMessage.className = `login-message ${type}`;
    }

    // API klaidų apdorojimas
    function getErrorMessage(data) {
        if (data?.message) {
            return data.message;
        }

        if (data?.title) {
            return data.title;
        }

        if (Array.isArray(data?.errors)) {
            return data.errors.join(" ");
        }

        if (data?.errors && typeof data.errors === "object") {
            return Object.values(data.errors).flat().join(" ");
        }

        return "Prisijungti nepavyko. Patikrinkite įvestus duomenis.";
    }

    // Prisijungimas
    loginForm.addEventListener("submit", async (event) => {
        event.preventDefault();

        const submitButton = loginForm.querySelector(
            'button[type="submit"]'
        );

        const originalButtonContent = submitButton.innerHTML;

        const email = document.getElementById("email").value.trim();
        const password = passwordInput.value;

        let loginSucceeded = false;

        loginMessage.textContent = "";
        loginMessage.className = "login-message";

        submitButton.disabled = true;
        submitButton.textContent = "Jungiamasi...";

        try {
            const response = await fetch("/api/auth/login", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    email: email,
                    password: password
                })
            });

            const data = await response.json().catch(() => ({}));

            if (!response.ok) {
                throw new Error(getErrorMessage(data));
            }

            const accessToken = data.accessToken ?? data.AccessToken;
            const refreshToken = data.refreshToken ?? data.RefreshToken;

            if (!accessToken || !refreshToken) {
                throw new Error(
                    "Serverio atsakyme nerasti autentifikacijos tokenai."
                );
            }

            // Išsaugome tokenus
            sessionStorage.setItem(
                "autocare.accessToken",
                accessToken
            );

            sessionStorage.setItem(
                "autocare.refreshToken",
                refreshToken
            );

            sessionStorage.setItem(
                "autocare.accessTokenExpiresAt",
                data.accessTokenExpiresAt ?? data.AccessTokenExpiresAt ?? ""
            );

            sessionStorage.setItem(
                "autocare.refreshTokenExpiresAt",
                data.refreshTokenExpiresAt ?? data.RefreshTokenExpiresAt ?? ""
            );

            // Prisijungimas sėkmingas
            loginSucceeded = true;

            showMessage("Sėkmingai prisijungėte!", "success");

            submitButton.textContent = "Prisijungta!";

            setTimeout(() => {
                window.location.href = "/";
            }, 700);

        } catch (error) {
            console.error("Login klaida:", error);

            showMessage(
                error.message || "Nepavyko prisijungti prie serverio.",
                "error"
            );

        } finally {
            if (!loginSucceeded) {
                submitButton.disabled = false;
                submitButton.innerHTML = originalButtonContent;
            }
        }
    });
});