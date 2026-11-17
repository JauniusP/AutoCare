document.addEventListener("DOMContentLoaded", () => {
    const registerForm = document.getElementById("registerForm");

    if (!registerForm) {
        return;
    }

    const emailInput = document.getElementById("registerEmail");
    const passwordInput = document.getElementById("registerPassword");
    const confirmPasswordInput = document.getElementById("confirmPassword");

    const registerMessage = document.getElementById("registerMessage");

    const submitButton = registerForm.querySelector(
        'button[type="submit"]'
    );

    // Slaptažodžio rodymas / slėpimas
    document.querySelectorAll(".register-password-toggle")
        .forEach(button => {
            button.addEventListener("click", () => {
                const targetId = button.dataset.passwordTarget;
                const input = document.getElementById(targetId);

                const isPassword = input.type === "password";

                input.type = isPassword ? "text" : "password";

                button.setAttribute(
                    "aria-label",
                    isPassword ? "Slėpti slaptažodį" : "Rodyti slaptažodį"
                );
            });
        });

    // Pranešimų atvaizdavimas
    function showMessage(message, type = "error") {
        registerMessage.textContent = message;
        registerMessage.className = `register-message ${type}`;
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

        return "Registracija nepavyko. Patikrinkite įvestus duomenis.";
    }

    // Registracija
    registerForm.addEventListener("submit", async event => {
        event.preventDefault();

        const originalButtonContent = submitButton.innerHTML;
        let registrationSucceeded = false;

        registerMessage.textContent = "";
        registerMessage.className = "register-message";

        const email = emailInput.value.trim();
        const password = passwordInput.value;
        const confirmPassword = confirmPasswordInput.value;

        // Patikriname, ar slaptažodžiai sutampa
        if (password !== confirmPassword) {
            showMessage("Įvesti slaptažodžiai nesutampa.");
            return;
        }

        submitButton.disabled = true;
        submitButton.textContent = "Registruojama...";

        try {
            const response = await fetch("/api/auth/register", {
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
                    "Registracija įvyko, tačiau serveris negrąžino autentifikacijos tokenų."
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

            registrationSucceeded = true;

            showMessage(
                "Paskyra sėkmingai sukurta! Nukreipiama į pagrindinį puslapį...",
                "success"
            );

            submitButton.textContent = "Registracija sėkminga!";

            setTimeout(() => {
                window.location.href = "/";
            }, 1000);

        } catch (error) {
            console.error("Registracijos klaida:", error);

            showMessage(
                error.message || "Nepavyko susisiekti su serveriu.",
                "error"
            );

        } finally {
            if (!registrationSucceeded) {
                submitButton.disabled = false;
                submitButton.innerHTML = originalButtonContent;
            }
        }
    });
});