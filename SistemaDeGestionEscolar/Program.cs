using System.Globalization;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Data;

var cultura = new CultureInfo("es-BO");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages()
    // Las validaciones de CU07/CU08 dan sus propios mensajes en español.
    .AddMvcOptions(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

// SQL Server: base GestionEscolar3Grupos (ver database/ y README.md)
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ConexionSql>();
builder.Services.AddScoped<UsuarioActual>();
builder.Services.AddScoped<InscripcionRepository>();
builder.Services.AddScoped<RetiroRepository>();

// Controladores «control» del diagrama de clases (Panitas, Rodolfo Jiménez)
builder.Services.AddScoped<InscripcionesController>(); // CU07
builder.Services.AddScoped<RetirosController>();       // CU08

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
