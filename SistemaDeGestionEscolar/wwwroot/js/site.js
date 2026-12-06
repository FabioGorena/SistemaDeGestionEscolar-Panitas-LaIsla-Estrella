// SGE — confirmación de operaciones irreversibles (CU07 anular, CU08 retirar).
// Un formulario con data-confirm-dialog="id" abre ese <dialog> antes de enviarse;
// el botón [data-confirm-accept] del diálogo envía el formulario.
(function () {
  document.querySelectorAll('form[data-confirm-dialog]').forEach(function (form) {
    var dialog = document.getElementById(form.dataset.confirmDialog);
    if (!dialog || typeof dialog.showModal !== 'function') return;
    var confirmado = false;

    form.addEventListener('submit', function (e) {
      if (confirmado) return;
      if (!form.checkValidity()) return;
      e.preventDefault();
      var tipo = form.querySelector('input[name="Solicitud.Tipo"]:checked');
      var textoTipo = dialog.querySelector('[data-tipo-retiro]');
      if (tipo && textoTipo) textoTipo.textContent = tipo.value === 'Traslado' ? 'traslado' : 'retiro definitivo';
      dialog.showModal();
    });

    dialog.querySelector('[data-confirm-cancel]')?.addEventListener('click', function () { dialog.close(); });
    dialog.querySelector('[data-confirm-accept]')?.addEventListener('click', function () {
      confirmado = true;
      dialog.close();
      // El servidor exige Confirmado=true; sin JavaScript pide la confirmación en la misma página.
      var bandera = document.createElement('input');
      bandera.type = 'hidden';
      bandera.name = 'Confirmado';
      bandera.value = 'true';
      form.appendChild(bandera);
      var botones = form.querySelectorAll('button[type=submit]');
      botones.forEach(function (b) { b.disabled = true; });
      form.submit();
    });
  });

  // CU08: la unidad educativa de destino es obligatoria solo para traslados.
  var tipos = document.querySelectorAll('input[name="Solicitud.Tipo"]');
  var destino = document.getElementById('Solicitud_InstitucionDestino');
  var etiqueta = document.getElementById('etiqueta-destino');
  function actualizarDestino() {
    var traslado = document.querySelector('input[name="Solicitud.Tipo"]:checked')?.value === 'Traslado';
    if (!destino) return;
    destino.required = traslado;
    if (etiqueta) etiqueta.textContent = traslado
      ? 'Unidad educativa de destino (obligatorio)'
      : 'Unidad educativa de destino o respaldo documental (opcional)';
  }
  tipos.forEach(function (t) { t.addEventListener('change', actualizarDestino); });
  actualizarDestino();
})();
