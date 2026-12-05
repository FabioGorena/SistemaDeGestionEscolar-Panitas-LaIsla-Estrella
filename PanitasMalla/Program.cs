using Microsoft.EntityFrameworkCore;
using PanitasMalla.Data;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<EscolarContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EscolarContext>();
    await db.Database.EnsureCreatedAsync();
    await DatosDemo.Inicializar(db);
}
app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute(name: "default", pattern: "{controller=ControlAsignacionMaterias}/{action=Index}/{id?}");
app.Run();
