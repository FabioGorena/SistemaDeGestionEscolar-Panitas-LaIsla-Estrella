"use strict";
(() => {
    const sidebar = document.getElementById("app-sidebar");
    const backdrop = document.getElementById("sidebar-backdrop");
    const open = document.getElementById("open-sidebar");
    const close = document.getElementById("close-sidebar");
    const toggle = show => {
        sidebar.classList.toggle("-translate-x-full", !show);
        backdrop.classList.toggle("hidden", !show);
        open.setAttribute("aria-expanded", String(show));
        sidebar.inert = !show && !matchMedia("(min-width: 1024px)").matches;
        if (show) close.focus(); else open.focus();
    };
    sidebar.inert = !matchMedia("(min-width: 1024px)").matches;
    open.addEventListener("click", () => toggle(true));
    close.addEventListener("click", () => toggle(false));
    backdrop.addEventListener("click", () => toggle(false));
    matchMedia("(min-width: 1024px)").addEventListener("change", e => { sidebar.inert = !e.matches && open.getAttribute("aria-expanded") !== "true"; });
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && open.getAttribute("aria-expanded") === "true") toggle(false);
        if (e.key === "Tab" && open.getAttribute("aria-expanded") === "true" && !matchMedia("(min-width: 1024px)").matches) {
            const links = [...sidebar.querySelectorAll("button,a[href]")];
            if (e.shiftKey && document.activeElement === links[0]) { e.preventDefault(); links.at(-1).focus(); }
            else if (!e.shiftKey && document.activeElement === links.at(-1)) { e.preventDefault(); links[0].focus(); }
        }
    });
    const dialog = document.getElementById("confirmacion");
    let pending;
    document.querySelectorAll("form[data-confirm]").forEach(form => {
        form.addEventListener("submit", event => {
            if (form.dataset.confirmado === "true") return;
            if (!dialog?.showModal) { if (!confirm(form.dataset.confirm)) event.preventDefault(); return; }
            event.preventDefault();
            pending = form;
            document.getElementById("confirmacion-texto").textContent = form.dataset.confirm;
            dialog.showModal();
            document.getElementById("cancelar-confirmacion").focus();
        });
    });
    document.getElementById("cancelar-confirmacion")?.addEventListener("click", () => dialog.close());
    document.getElementById("aceptar-confirmacion")?.addEventListener("click", () => {
        if (!pending) return;
        pending.dataset.confirmado = "true";
        dialog.close();
        pending.requestSubmit();
    });
    const capacity = document.getElementById("Paralelo_CupoMaximo");
    const turn = document.getElementById("Paralelo_IdTurno");
    const course = document.getElementById("Paralelo_IdCurso");
    function preview() {
        if (!capacity) return;
        const value = capacity.validity.valid && capacity.value !== "" ? capacity.value : "—";
        document.getElementById("vista-capacidad").textContent = value;
        document.getElementById("vista-cupos").textContent = value;
        document.getElementById("vista-horario").textContent = turn.selectedOptions[0]?.dataset.horario ?? "Seleccione un turno.";
        let count = 0;
        document.querySelectorAll("[data-curso]").forEach(row => { row.hidden = row.dataset.curso !== course.value; if (!row.hidden) count++; });
        document.getElementById("sin-paralelos").hidden = count > 0;
    }
    capacity?.addEventListener("input", preview);
    turn?.addEventListener("change", preview);
    course?.addEventListener("change", preview);
    document.querySelectorAll("form").forEach(form => form.addEventListener("reset", () => setTimeout(preview, 0)));
    preview();
})();
