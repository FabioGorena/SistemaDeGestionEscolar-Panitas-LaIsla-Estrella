const menu = document.querySelector("#menu-movil");
const abrirMenu = document.querySelector("[data-abrir-menu]");

if (menu && abrirMenu) {
    abrirMenu.setAttribute("aria-expanded", "false");
    abrirMenu.addEventListener("click", () => {
        menu.showModal();
        abrirMenu.setAttribute("aria-expanded", "true");
    });
    menu.querySelector("[data-cerrar-menu]").addEventListener("click", () => menu.close());
    menu.addEventListener("close", () => abrirMenu.setAttribute("aria-expanded", "false"));
    matchMedia("(min-width: 981px)").addEventListener("change", ({ matches }) => {
        if (matches && menu.open) menu.close();
    });
}

for (const control of document.querySelectorAll("[data-password-toggle]")) {
    const password = document.getElementById(control.getAttribute("aria-controls"));
    control.addEventListener("click", () => {
        const visible = password.type === "password";
        password.type = visible ? "text" : "password";
        control.setAttribute("aria-pressed", String(visible));
        control.setAttribute("aria-label", visible ? "Ocultar contraseña" : "Mostrar contraseña");
        control.querySelector(".icon").textContent = visible ? "visibility_off" : "visibility";
    });
}

for (const form of document.querySelectorAll("[data-carga]")) {
    const status = form.querySelector("[data-estado-carga]");
    const submit = form.querySelector("button[type=submit]");
    form.addEventListener("submit", () => {
        status.hidden = false;
        submit.disabled = true;
    });
    window.addEventListener("pageshow", () => {
        status.hidden = true;
        submit.disabled = false;
    });
}

const confirmacion = document.querySelector("#confirmacion");

if (confirmacion) {
    let pendiente;
    let confirmado;
    const aceptar = confirmacion.querySelector("[data-aceptar-confirmacion]");
    const cancelar = confirmacion.querySelector("[data-cancelar-confirmacion]");
    for (const formulario of document.querySelectorAll("form[data-confirmar]")) {
        formulario.addEventListener("submit", event => {
            if (confirmado === formulario) return;
            event.preventDefault();
            pendiente = { formulario, boton: event.submitter };
            const accion = formulario.dataset.confirmar;
            confirmacion.querySelector("h2").textContent = "¿" + accion + "?";
            confirmacion.querySelector("p").textContent = formulario.dataset.confirmarDetalle;
            aceptar.textContent = accion;
            confirmacion.showModal();
        });
    }
    cancelar.addEventListener("click", () => confirmacion.close());
    aceptar.addEventListener("click", () => {
        if (!pendiente) return;
        const { formulario, boton } = pendiente;
        confirmacion.close();
        confirmado = formulario;
        try {
            formulario.requestSubmit(boton ?? undefined);
        } finally {
            confirmado = undefined;
        }
    });
    confirmacion.addEventListener("close", () => { pendiente = undefined; });
}

// CU01: muestra solo los datos específicos del tipo de recurso seleccionado.
for (const selector of document.querySelectorAll("[data-tipo-recurso]")) {
    const formulario = selector.form ?? selector.closest("form");
    const actualizar = () => {
        for (const seccion of formulario.querySelectorAll("[data-seccion-tipo]")) {
            const activa = seccion.dataset.seccionTipo === selector.value;
            seccion.hidden = !activa;
            for (const campo of seccion.querySelectorAll("input, select, textarea")) campo.disabled = !activa;
        }
    };
    selector.addEventListener("change", actualizar);
    actualizar();
}
