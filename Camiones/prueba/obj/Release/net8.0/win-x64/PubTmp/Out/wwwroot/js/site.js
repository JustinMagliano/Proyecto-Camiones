// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


document.addEventListener("DOMContentLoaded", function () {
    const toggleButtons = document.querySelectorAll(".toggle-options");

    toggleButtons.forEach(btn => {
        btn.addEventListener("click", function (e) {
            const id = this.getAttribute("data-id");
            const menu = document.getElementById("options-" + id);


            document.querySelectorAll(".options-menu").forEach(opt => {
                if (opt !== menu) opt.classList.add("d-none");
            });


            menu.classList.toggle("d-none");


            document.addEventListener("click", function handler(event) {
            if (!btn.contains(event.target) && !menu.contains(event.target)) {
                    menu.classList.add("d-none");
                    document.removeEventListener("click", handler);
                }
            });
        });
    });
});
