import assert from 'node:assert/strict';
import { spawn, spawnSync } from 'node:child_process';
import { once } from 'node:events';
import { mkdir, mkdtemp, readFile, rename, rm, rmdir, writeFile } from 'node:fs/promises';
import { createServer } from 'node:net';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { setTimeout as delay } from 'node:timers/promises';
import { randomUUID } from 'node:crypto';
import { test } from 'node:test';

// LA_ISLA_SQL apunta al script SQL del equipo. LA_ISLA_PLAYWRIGHT puede apuntar a playwright-core/index.mjs.
const repositorio = fileURLToPath(new URL('..', import.meta.url));
const proyecto = join(repositorio, 'SistemaDeGestionEscolar');
const servidor = '(localdb)\\MSSQLLocalDB';
const base = 'LaIslaPruebas_' + randomUUID().replaceAll('-', '');
const pdf = Buffer.from('%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nendobj\n%%EOF\n');

function ejecutar(comando, argumentos, opciones = {}) {
    const resultado = spawnSync(comando, argumentos, { encoding: 'utf8', timeout: 120_000, ...opciones });
    if (resultado.error) throw resultado.error;
    assert.equal(resultado.status, 0, resultado.stdout + resultado.stderr);
    return resultado.stdout.trim();
}

function sql(consulta, destino = base) {
    return ejecutar('sqlcmd', ['-S', servidor, '-d', destino, '-E', '-C', '-I', '-b', '-X1',
        '-f', '65001', '-h', '-1', '-W', '-s', '|', '-Q', 'SET NOCOUNT ON; ' + consulta]);
}

function sesion(url) {
    const cookies = new Map();
    async function pedir(ruta, opciones = {}) {
        const respuesta = await fetch(new URL(ruta, url), {
            ...opciones, redirect: 'manual', signal: AbortSignal.timeout(10_000),
            headers: { Cookie: [...cookies].map(([nombre, valor]) => nombre + '=' + valor).join('; ') }
        });
        for (const cabecera of respuesta.headers.getSetCookie()) {
            const par = cabecera.split(';')[0];
            const separador = par.indexOf('=');
            cookies.set(par.slice(0, separador), par.slice(separador + 1));
        }
        return respuesta;
    }

    async function publicar(ruta, campos, archivo) {
        const formulario = await pedir(ruta);
        assert.equal(formulario.status, 200, ruta);
        const contenido = await formulario.text();
        const token = contenido.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)?.[1];
        assert.ok(token, 'Falta el token del formulario ' + ruta);
        const datos = archivo ? new FormData() : new URLSearchParams();
        for (const [campo, valor] of Object.entries(campos)) datos.set(campo, valor);
        datos.set('__RequestVerificationToken', token);
        if (archivo) datos.set('Adjunto', new Blob([archivo.bytes]), archivo.nombre);
        return pedir(ruta, { method: 'POST', body: datos });
    }

    return { pedir, publicar, cookies };
}

async function entrar(url, usuario) {
    const cliente = sesion(url);
    const respuesta = await cliente.publicar('/Acceso', { idUsuario: usuario });
    assert.equal(respuesta.status, 302);
    return cliente;
}

async function html(cliente, ruta) {
    const respuesta = await cliente.pedir(ruta);
    const cuerpo = await respuesta.text();
    assert.equal(respuesta.status, 200, ruta + ': ' + cuerpo.slice(0, 1200));
    return cuerpo;
}

async function iniciarApp(temporal, almacenamiento) {
    const reserva = createServer();
    reserva.listen(0, '127.0.0.1');
    await once(reserva, 'listening');
    const puerto = reserva.address().port;
    await new Promise((fin, error) => reserva.close(e => e ? error(e) : fin()));

    const url = 'http://127.0.0.1:' + puerto;
    const salida = join(temporal, 'app');
    ejecutar('dotnet', ['build', join(proyecto, 'SistemaDeGestionEscolar.csproj'), '--nologo', '-o', salida]);
    const proceso = spawn('dotnet', [join(salida, 'SistemaDeGestionEscolar.dll')], {
        cwd: proyecto,
        env: {
            ...process.env,
            ASPNETCORE_ENVIRONMENT: 'Development',
            ASPNETCORE_URLS: url,
            ConnectionStrings__GestionEscolar: 'Server=' + servidor + ';Database=' + base
                + ';Trusted_Connection=True;TrustServerCertificate=True',
            Reloj__FechaHoraSimulada: '2026-12-03T08:00:00',
            Archivos__RutaBase: almacenamiento
        },
        stdio: ['ignore', 'pipe', 'pipe']
    });
    let registro = '';
    proceso.stdout.on('data', datos => { registro += datos; });
    proceso.stderr.on('data', datos => { registro += datos; });

    for (let intento = 0; intento < 100 && proceso.exitCode === null; intento++) {
        try {
            const respuesta = await fetch(url + '/Acceso', { signal: AbortSignal.timeout(1000) });
            await respuesta.text();
            if (respuesta.ok) return { url, proceso };
        } catch {
            // Kestrel aún no escucha en el puerto reservado.
        }
        await delay(100);
    }
    proceso.kill();
    throw new Error('La aplicación de pruebas no inició.\n' + registro);
}

test('UC3, UC4, UC5 y UC8 con datos ficticios y SQL Server LocalDB', async t => {
    assert.ok(process.env.LA_ISLA_SQL, 'Defina LA_ISLA_SQL con la ruta del script SQL del equipo.');
    const temporal = await mkdtemp(join(tmpdir(), 'LaIsla-pruebas-'));
    const almacenamiento = join(temporal, 'adjuntos');
    let app;
    let basePreparada = false;
    t.after(async () => {
        try {
            if (app?.proceso.exitCode === null) {
                const cerrado = once(app.proceso, 'exit');
                app.proceso.kill();
                await cerrado;
            }
            if (basePreparada) sql("IF DB_ID(N'" + base + "') IS NOT NULL DROP DATABASE [" + base + "];", 'master');
        } finally {
            assert.equal(resolve(dirname(temporal)), resolve(tmpdir()));
            await rm(temporal, { recursive: true, force: true });
        }
    });

    assert.equal(sql("SELECT IIF(DB_ID(N'" + base + "') IS NULL, 1, 0);", 'master'), '1');
    const inicial = await readFile(process.env.LA_ISLA_SQL, 'utf8');
    assert.match(inicial, /CREATE DATABASE GestionEscolar3Grupos/);
    const script = join(temporal, 'datos.sql');
    await writeFile(script, 'SET ARITHABORT ON;\nGO\n' + inicial.replaceAll('GestionEscolar3Grupos', base));
    basePreparada = true;
    ejecutar('sqlcmd', ['-S', servidor, '-E', '-C', '-I', '-b', '-X1', '-f', '65001', '-i', script]);

    const [otroEstudiante, usuarioOtroCurso] = sql(`
        INSERT dbo.Persona (ci, nombres, apellidos) VALUES (N'PRUEBA3458', N'Alex', N'Curso B');
        DECLARE @persona int = SCOPE_IDENTITY();
        INSERT dbo.Usuario (idPersona, idRol, nombreUsuario, contrasenaHash)
            SELECT @persona, idRol, N'alexPrueba', N'SIMULADO' FROM dbo.Rol WHERE nombre = N'Estudiante';
        DECLARE @usuario int = SCOPE_IDENTITY();
        INSERT dbo.Estudiante (idPersona, codigoRude, fechaIngreso, estado)
            VALUES (@persona, N'PRUEBA3458', '20260202', N'Activo');
        INSERT dbo.Inscripcion (idEstudiante, idParalelo, idGestion, idUsuarioRegistro, fechaInscripcion, estado)
            VALUES (@persona, 2, 1, 2, '20260202', N'Activa');
        SELECT @persona, @usuario;
    `).split('|');

    app = await iniciarApp(temporal, almacenamiento);
    const docente = await entrar(app.url, 3);
    const docenteAjeno = await entrar(app.url, 4);
    const estudiante = await entrar(app.url, 9);
    const ajeno = await entrar(app.url, usuarioOtroCurso);
    const tutor = await entrar(app.url, 8);
    let tarea;
    let archivo;
    let rutaArchivo;
    let tareaCerrada;

    const asignar = '/Tareas/Asignar?IdAsignacion=1';
    const datosPublicacion = {
        IdAsignacion: '1', 'Entrada.Titulo': 'Ejercicios ficticios UC3458', 'Entrada.Descripcion': 'Descripción de prueba',
        'Entrada.FechaEntrega': '2026-12-10T17:00', 'Entrada.EsCalificada': 'true'
    };

    await t.test('UC3: publicación, tamaño, formato real, curso y adjunto compartido', async () => {
        for (const [nombre, bytes] of [
            ['guia.txt', pdf], ['simulado.pdf', Buffer.from('Texto sin cabecera PDF')],
            ['grande.pdf', Buffer.concat([pdf, Buffer.alloc(10_485_761 - pdf.length)])]
        ]) {
            const respuesta = await docente.publicar(asignar, datosPublicacion, { nombre, bytes });
            assert.equal(respuesta.status, 200);
            assert.match(await respuesta.text(), /El archivo no es v.*lido/);
        }
        const ajena = await docente.publicar(asignar, { ...datosPublicacion, IdAsignacion: '2' });
        assert.match(await ajena.text(), /No dicta/);
        assert.equal(sql("SELECT COUNT(*) FROM dbo.Tarea WHERE titulo = N'Ejercicios ficticios UC3458';"), '0');

        const publicada = await docente.publicar(asignar, datosPublicacion, { nombre: 'guia.pdf', bytes: pdf });
        assert.equal(publicada.status, 302, await publicada.text());
        [tarea, archivo, rutaArchivo] = sql(`
            SELECT t.idTarea, a.idArchivo, a.ruta FROM dbo.Tarea AS t
            JOIN dbo.ArchivoAdjunto AS a ON a.idTarea = t.idTarea WHERE t.titulo = N'Ejercicios ficticios UC3458';
        `).split('|');
        assert.ok(tarea && archivo && rutaArchivo);

        const cerrada = await docente.publicar(asignar, { ...datosPublicacion, 'Entrada.Titulo': 'Evaluación histórica ficticia' });
        assert.equal(cerrada.status, 302);
        tareaCerrada = sql("SELECT idTarea FROM dbo.Tarea WHERE titulo = N'Evaluación histórica ficticia';");
    });

    await t.test('UC4: nota UC1, reintentos simultáneos, escala, terceros y periodo cerrado', async () => {
        const ruta = '/Tareas/Calificar?IdTarea=' + tarea + '&IdPeriodo=3';
        assert.match(await html(docente, ruta), /Nota de /);
        assert.doesNotMatch(await html(docenteAjeno, ruta), /Nota de /);
        const entrada = { IdTarea: tarea, IdPeriodo: '3', 'Entrada.Notas[1]': '93' };
        const fueraDeEscala = await docente.publicar(ruta, { ...entrada, 'Entrada.Notas[1]': '101' });
        assert.match(await fueraDeEscala.text(), /entero entre 1 y 100/);
        const notaAjena = await docenteAjeno.publicar('/Tareas/Calificar?IdTarea=2&IdPeriodo=3', entrada);
        assert.match(await notaAjena.text(), /No dicta/);
        const tresVeces = await Promise.all([1, 2, 3].map(() => docente.publicar(ruta, entrada)));
        assert.ok(tresVeces.every(r => r.status === 302));
        assert.equal(sql("SELECT COUNT(*) FROM dbo.Calificacion WHERE descripcion LIKE N'Tarea #" + tarea + ":%';"), '1');
        assert.equal(sql(`
            SELECT CAST(c.nota AS int), c.estado, e.estadoEntrega FROM dbo.EntregaTarea AS e
            JOIN dbo.Calificacion AS c ON c.idCalificacion = e.idCalificacion
            WHERE e.idTarea = ${tarea} AND e.idInscripcion = 1;`), '93|Publicada|Pendiente');

        const pasado = '/Tareas/Calificar?IdTarea=' + tareaCerrada + '&IdPeriodo=1';
        const capturaCerrada = { IdTarea: tareaCerrada, IdPeriodo: '1', 'Entrada.Notas[1]': '84' };
        const borrador = await docente.publicar(pasado, capturaCerrada);
        assert.equal(borrador.status, 302, await borrador.text());
        assert.equal((await docente.publicar(pasado, capturaCerrada)).status, 302);
        assert.equal(sql(`
            SELECT c.estado, s.estado FROM dbo.EntregaTarea AS e
            JOIN dbo.Calificacion AS c ON c.idCalificacion = e.idCalificacion
            JOIN dbo.SolicitudAutorizacion AS s ON s.idCalificacion = c.idCalificacion
            WHERE e.idTarea = ${tareaCerrada} AND e.idInscripcion = 1;`), 'Borrador|Pendiente');
    });

    await t.test('UC5: horario, orden, adjunto, lista vacía, curso ajeno y almacenamiento caído', async () => {
        const agenda = await html(estudiante, '/Estudiantes/Tareas');
        assert.match(agenda, /Horario semanal/);
        assert.match(agenda, /07:30/);
        assert.match(agenda, /Ejercicios de ecuaciones/);
        assert.match(agenda, /Ejercicios ficticios UC3458/);
        assert.ok(agenda.indexOf('Ejercicios de ecuaciones') < agenda.indexOf(datosPublicacion['Entrada.Titulo']));
        assert.match(await html(ajeno, '/Estudiantes/Tareas'), /Todav.*no hay tareas para tu curso/);
        const detalle = '/Estudiantes/Tarea/' + tarea;
        const descargar = detalle + '?handler=Descargar&archivo=' + archivo;
        assert.match(await html(estudiante, detalle), /guia\.pdf/);
        const descarga = await estudiante.pedir(descargar);
        assert.equal(descarga.headers.get('content-type'), 'application/pdf');
        assert.deepEqual(Buffer.from(await descarga.arrayBuffer()), pdf);
        assert.equal((await ajeno.pedir(detalle)).status, 404);
        assert.equal((await ajeno.pedir(descargar)).status, 404);
        assert.equal((await estudiante.pedir('/Estudiantes/Tarea/1?handler=Descargar&archivo=' + archivo)).status, 404);

        const rutaFisica = join(almacenamiento, rutaArchivo);
        await rename(rutaFisica, rutaFisica + '.prueba');
        try {
            assert.equal((await estudiante.pedir(descargar)).status, 404);
            await mkdir(rutaFisica);
            try {
                assert.equal((await estudiante.pedir(descargar)).status, 503);
            } finally {
                await rmdir(rutaFisica);
            }
        } finally {
            await rename(rutaFisica + '.prueba', rutaFisica);
        }
        sql("UPDATE dbo.Tarea SET estado = N'Anulada' WHERE idTarea = " + tarea + ";");
        assert.equal((await estudiante.pedir(detalle)).status, 404);
        assert.equal((await estudiante.pedir(descargar)).status, 404);
        assert.doesNotMatch(await html(estudiante, '/Estudiantes/Tareas'), /Ejercicios ficticios UC3458/);
    });

    await t.test('UC8: notas propias y publicadas, hijo vinculado, asistencia y periodo vacío', async () => {
        const ruta = '/Consultas/Calificaciones';
        const propias = await html(estudiante, ruta + '?idEstudiante=8&idPeriodo=3');
        assert.match(propias, /Ejercicios ficticios UC3458/);
        assert.match(propias, />93</);
        assert.doesNotMatch(propias, /id="asistencia"|Pr.*ctica de redacci/);
        const vinculadas = await html(tutor, ruta + '?idEstudiante=8&idPeriodo=3');
        assert.match(vinculadas, /Ejercicios ficticios UC3458/);
        assert.match(vinculadas, /id="asistencia"/);
        assert.match(vinculadas, /Presente/);
        assert.equal((await tutor.pedir(ruta + '?idEstudiante=' + otroEstudiante)).status, 404);
        assert.equal((await estudiante.pedir(ruta + '?idEstudiante=9')).status, 404);
        assert.equal((await docente.pedir(ruta)).status, 302);
        assert.doesNotMatch(await html(estudiante, ruta + '?idPeriodo=1'), /Evaluaci.*hist.*rica ficticia/);
        const vacio = await html(tutor, ruta + '?idEstudiante=8&idPeriodo=1');
        assert.match(vacio, /No hay calificaciones publicadas/);
        assert.match(vacio, /No hay registros de asistencia/);
    });

    await t.test('UC5: agenda inferior a un segundo en LocalDB', async () => {
        const inicio = performance.now();
        await html(estudiante, '/Estudiantes/Tareas');
        const ms = Math.round(performance.now() - inicio);
        t.diagnostic('Agenda autenticada en LocalDB: ' + ms + ' ms');
        assert.ok(ms < 1_000, 'La agenda tardó ' + ms + ' ms');
    });

    await t.test('UC5: navegación y diseño móvil a 390 px', { skip: !process.env.LA_ISLA_PLAYWRIGHT }, async () => {
        const { chromium } = await import(pathToFileURL(process.env.LA_ISLA_PLAYWRIGHT));
        const navegador = await chromium.launch({ channel: 'msedge' });
        try {
            const contexto = await navegador.newContext({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
            await contexto.addCookies([...estudiante.cookies].map(([name, value]) => ({ name, value, url: app.url })));
            const pagina = await contexto.newPage();
            const respuesta = await pagina.goto(app.url + '/Estudiantes/Tareas');
            assert.equal(respuesta.status(), 200);
            await pagina.getByRole('heading', { name: 'Horario semanal' }).waitFor();
            assert.equal(await pagina.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
            await pagina.getByRole('button', { name: 'Menú' }).click();
            await pagina.getByRole('link', { name: 'Mis calificaciones' }).click();
            await pagina.getByRole('heading', { name: 'Calificaciones publicadas' }).waitFor();
            assert.equal(await pagina.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
        } finally {
            await navegador.close();
        }
    });
});
