document.querySelectorAll("[data-sidebar-toggle]").forEach((toggle) => {
    toggle.addEventListener("click", () => {
        const isOpen = document.body.classList.toggle("sidebar-open");
        const button = document.querySelector(".menu-toggle");
        if (button) {
            button.setAttribute("aria-expanded", String(isOpen));
        }
    });
});

document.querySelectorAll("[data-dismiss-toast]").forEach((button) => {
    button.addEventListener("click", () => button.closest(".toast-message")?.remove());
});

document.querySelectorAll("[data-dialog-open]").forEach((button) => {
    button.addEventListener("click", () => {
        document.getElementById(button.dataset.dialogOpen)?.showModal();
    });
});

document.querySelectorAll("[data-dialog-close]").forEach((button) => {
    button.addEventListener("click", () => button.closest("dialog")?.close());
});
