// Lista de asistencia: resalta las filas, muestra la hora de llegada solo para atrasos y mantiene el conteo vivo.
(function () {
    const filas = document.querySelectorAll('[data-fila]');
    if (!filas.length) return;

    function plural(n, singular, plural) { return n === 1 ? singular : plural; }

    function actualizar() {
        let p = 0, f = 0, a = 0;
        filas.forEach(function (fila) {
            const marcado = fila.querySelector('input[type=radio]:checked');
            const estado = marcado ? marcado.value : 'Presente';
            fila.classList.toggle('es-falta', estado === 'Falta');
            fila.classList.toggle('es-atraso', estado === 'Atraso');
            fila.querySelector('[data-hora]').hidden = estado !== 'Atraso';
            if (estado === 'Falta') f++; else if (estado === 'Atraso') a++; else p++;
        });
        document.getElementById('contP').textContent = p;
        document.getElementById('contF').textContent = f;
        document.getElementById('contA').textContent = a;
        document.getElementById('txtP').textContent = plural(p, 'presente', 'presentes');
        document.getElementById('txtF').textContent = plural(f, 'falta', 'faltas');
        document.getElementById('txtA').textContent = plural(a, 'atraso', 'atrasos');
    }

    document.querySelectorAll('[data-fila] input[type=radio]').forEach(function (r) { r.addEventListener('change', actualizar); });
    document.getElementById('todosPresentes').addEventListener('click', function () {
        filas.forEach(function (fila) { fila.querySelector('input[value=Presente]').checked = true; });
        actualizar();
    });
    actualizar();
})();
