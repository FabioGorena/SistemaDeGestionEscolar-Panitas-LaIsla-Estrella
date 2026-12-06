using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Modulos.Malla.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddDbContext<EscolarContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MallaCurricularDemo")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:MallaCurricularDemo.")));

var app = builder.Build();

// CU03/CU04: inicializacion de demostracion voluntaria. No modifica el esquema institucional.
if (builder.Configuration.GetValue<bool>("MallaCurricular:InicializarDemo"))
{
    var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(
        builder.Configuration.GetConnectionString("MallaCurricularDemo"));
    if (!string.Equals(connection.InitialCatalog, "PanitasMallaFabrizioDB", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("La inicializacion solo se permite en la base de demostracion.");
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EscolarContext>();
    await db.Database.EnsureCreatedAsync();
    await DatosDemo.Inicializar(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

