// CU05: recarga el combo de paralelos (con cupos libres) al cambiar gestión o curso.
(function () {
    const combo = document.getElementById('cmbParalelo');
    if (!combo) return;
    const gestion = document.getElementById('Inscripcion_IdGestion');
    const curso = document.getElementById('Inscripcion_IdCurso');

    function opcion(valor, texto, deshabilitada) {
        const o = document.createElement('option');
        o.value = valor;
        o.textContent = texto;
        o.disabled = !!deshabilitada;
        return o;
    }

    async function cargar() {
        combo.replaceChildren(opcion('0', 'Cargando…'));
        if (gestion.value === '0' || curso.value === '0') {
            combo.replaceChildren(opcion('0', 'Elija gestión y curso…'));
            return;
        }
        try {
            const url = new URL(combo.dataset.url, window.location.origin);
            url.searchParams.set('idGestion', gestion.value);
            url.searchParams.set('idCurso', curso.value);
            const respuesta = await fetch(url);
            if (!respuesta.ok) throw new Error(respuesta.statusText);
            const lista = await respuesta.json();
            const opciones = [opcion('0', lista.length ? 'Seleccione…' : 'El curso no tiene paralelos activos')];
            for (const p of lista) {
                opciones.push(opcion(p.idParalelo,
                    `${p.nombre} — ${p.cuposDisponibles} de ${p.cupoMaximo} cupos libres`));
            }
            combo.replaceChildren(...opciones);
        } catch {
            combo.replaceChildren(opcion('0', 'No se pudieron cargar los paralelos'));
        }
    }

    document.querySelectorAll('[data-paralelos-origen]').forEach(s => s.addEventListener('change', cargar));
})();
