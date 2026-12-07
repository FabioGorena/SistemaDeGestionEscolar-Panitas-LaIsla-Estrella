using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Consultas;
using SistemaDeGestionEscolar.Servicios.Tareas;

var builder = WebApplication.CreateBuilder(args);

// ---- Base de datos (esquema existente, sin migraciones) ----
builder.Services.AddDbContext<GestionEscolarContext>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("GestionEscolar")
        ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:GestionEscolar.")));

// ---- Sesión (módulo Seguridad simulado: se elige un usuario en /Acceso) ----
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.Cookie.Name = "GestionEscolar.Sesion";
        opciones.Cookie.HttpOnly = true;
        opciones.LoginPath = "/Acceso";
        opciones.AccessDeniedPath = "/Acceso/Denegado";
        opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
        opciones.SlidingExpiration = true;
    });
builder.Services.AddAuthorization(Politicas.Registrar);
builder.Services.AddScoped<UsuarioActual>();

// ---- Servicios comunes (compartidos por todos los casos de uso) ----
builder.Services.AddSingleton<IReloj, Reloj>();
builder.Services.AddSingleton<IAlmacenArchivos, AlmacenArchivos>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<NotificacionService>();
builder.Services.AddScoped<ContextoAcademicoService>();

// ---- Casos de uso de Aaron: UC2, UC3, UC6, UC7 ----
builder.Services.AddScoped<ModificacionCalificacionService>();
builder.Services.AddScoped<RegistroCalificacionesService>();
builder.Services.AddScoped<ReporteRendimientoService>();
builder.Services.AddScoped<EmisionBoletaService>();
builder.Services.AddScoped<AsignacionTareaService>();
builder.Services.AddScoped<ConsultaEstudiantilService>();
builder.Services.AddScoped<RegistroAsistenciaService>();
builder.Services.AddScoped<JustificacionService>();
builder.Services.AddScoped<SolicitudAutorizacionService>();
// UC12 es de Santi: esta implementación provisional se reemplaza registrando la definitiva aquí.
builder.Services.AddScoped<INotificadorFaltasRecurrentes, NotificadorFaltasRecurrentesProvisional>();

builder.Services.AddRazorPages(opciones =>
{
    opciones.Conventions.AuthorizeFolder("/");
    opciones.Conventions.AllowAnonymousToFolder("/Acceso");
    opciones.Conventions.AllowAnonymousToPage("/Error");
    opciones.Conventions.AllowAnonymousToPage("/Privacy");
    // Autorización por rol de cada área (el servicio vuelve a verificar la titularidad de los datos).
    opciones.Conventions.AuthorizeFolder("/Calificaciones", Politicas.Profesor);
    opciones.Conventions.AuthorizeFolder("/Reportes", Politicas.ProfesorODirector);
    opciones.Conventions.AuthorizeFolder("/Secretaria", Politicas.Secretaria);
    opciones.Conventions.AuthorizeFolder("/Tareas", Politicas.Profesor);
    opciones.Conventions.AuthorizeFolder("/Estudiantes", Politicas.Estudiante);
    opciones.Conventions.AuthorizeFolder("/Consultas", Politicas.EstudianteOTutor);
    opciones.Conventions.AuthorizeFolder("/Profesor", Politicas.Profesor);
    opciones.Conventions.AuthorizeFolder("/Director", Politicas.Director);
    opciones.Conventions.AuthorizeFolder("/Asistencia", Politicas.ProfesorODirector);
    opciones.Conventions.AuthorizePage("/Asistencia/Registrar", Politicas.Profesor);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
