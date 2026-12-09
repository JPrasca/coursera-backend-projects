document.getElementById("safeVaultForm")?.addEventListener("submit", async (event) => {
    event.preventDefault();

    const form = event.currentTarget;
    const output = document.getElementById("output");
    const formData = new FormData(form);

    try {
        const response = await fetch("/submit", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                username: formData.get("username"),
                email: formData.get("email")
            })
        });

        const payload = await response.json();
        // Uso exclusivo de textContent para evitar DOM-based XSS (nunca innerHTML).
        output.textContent = JSON.stringify({ status: response.status, data: payload }, null, 2);
    } catch (error) {
        output.textContent = "Error al conectar con el servidor SafeVault.";
    }
});
