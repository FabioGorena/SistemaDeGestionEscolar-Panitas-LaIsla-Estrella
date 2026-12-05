using Estrella.Application;
using Estrella.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Web.Seguridad;

internal static class ComandoCuentas
{
    public const string Opcion = "--aprovisionar-cuentas";

    public static async Task<int> EjecutarAsync(IServiceProvider services, string[] args)
    {
        if (args.Length is < 3 or > 4 || args[1] != "--servidor"
            || (args.Length == 4 && args[3] != "--entrada-redirigida"))
        {
            Console.Error.WriteLine("Uso: --aprovisionar-cuentas --servidor <INSTANCIA_SQL> [--entrada-redirigida]");
            return 2;
        }

        using var cancelacion = new CancellationTokenSource();
        ConsoleCancelEventHandler cancelar = (_, e) => { e.Cancel = true; cancelacion.Cancel(); };
        Console.CancelKeyPress += cancelar;
        try
        {
            using var scope = services.CreateScope();
            var alta = scope.ServiceProvider.GetRequiredService<AprovisionamientoCuentas>();
            var servidor = await alta.VerificarDestinoAsync(args[2], cancelacion.Token);
            Console.WriteLine($"Destino verificado: {servidor} / {AprovisionamientoCuentas.BaseEsperada}.");
            var faltantes = await alta.BuscarFaltantesAsync(cancelacion.Token);
            if (faltantes.Length == 0)
            {
                Console.WriteLine("Las tres cuentas de prueba ya están aprovisionadas.");
                return 0;
            }

            var entradaRedirigida = args.Length == 4;
            if (Console.IsInputRedirected != entradaRedirigida)
            {
                Console.Error.WriteLine("Usa una terminal interactiva o habilita explícitamente la entrada desde el gestor local.");
                return 2;
            }

            var claves = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var cuenta in faltantes)
            {
                cancelacion.Token.ThrowIfCancellationRequested();
                claves.Add(cuenta.Usuario, entradaRedirigida ? Console.ReadLine() ?? "" : LeerOculta(cuenta.Usuario));
            }

            var nuevas = await alta.CrearAsync(args[2], claves, cancelacion.Token);
            Console.WriteLine($"Cuentas nuevas: {nuevas}. Se verificaron los tres perfiles.");
            return 0;
        }
        catch (ConflictoAprovisionamientoException error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
        catch (Exception error) when (error is DatosNoDisponiblesException or DbUpdateException)
        {
            Console.Error.WriteLine("SQL Server no completó el alta. Verifica el acceso y vuelve a ejecutar el comando.");
            return 1;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Alta cancelada.");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= cancelar;
        }
    }

    private static string LeerOculta(string usuario)
    {
        Console.Write($"Contraseña temporal para {usuario}: ");
        var caracteres = new List<char>(256);
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter)
                break;
            if (tecla.Key == ConsoleKey.Escape)
                throw new OperationCanceledException();
            if (tecla.Key == ConsoleKey.Backspace && caracteres.Count > 0)
                caracteres.RemoveAt(caracteres.Count - 1);
            else if (!char.IsControl(tecla.KeyChar) && caracteres.Count < 257)
                caracteres.Add(tecla.KeyChar);
        }

        Console.WriteLine();
        return new string(caracteres.ToArray());
    }
}
