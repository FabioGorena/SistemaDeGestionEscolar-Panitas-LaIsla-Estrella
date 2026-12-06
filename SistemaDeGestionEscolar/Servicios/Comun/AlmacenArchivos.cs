namespace SistemaDeGestionEscolar.Servicios.Comun;

public record ArchivoGuardado(string Nombre, string Formato, long TamanoBytes, string RutaRelativa);

public record AdjuntoDescarga(Stream Contenido, string Nombre, string TipoContenido);

public interface IAlmacenArchivos
{
    /// <summary>Valida (tamaño y extensión) y guarda el archivo fuera de wwwroot.</summary>
    Task<ArchivoGuardado> GuardarAsync(IFormFile archivo, string subcarpeta, IReadOnlyCollection<string> extensionesPermitidas,
        CancellationToken ct = default);

    /// <summary>Abre un archivo guardado; null si no existe físicamente.</summary>
    Stream? Abrir(string rutaRelativa);

    /// <summary>Elimina un archivo físico (solo para limpiar cuando falla una transacción).</summary>
    void EliminarSiExiste(string rutaRelativa);
}

/// <summary>Guarda adjuntos bajo <c>Archivos:RutaBase</c> (por defecto App_Data/archivos del contenido de la app).</summary>
public class AlmacenArchivos : IAlmacenArchivos
{
    public const long TamanoMaximoBytes = 10_485_760; // 10 MB

    private readonly string _rutaBase;

    public AlmacenArchivos(IConfiguration configuracion, IWebHostEnvironment entorno)
    {
        var ruta = configuracion["Archivos:RutaBase"];
        if (string.IsNullOrWhiteSpace(ruta)) ruta = Path.Combine("App_Data", "archivos");
        _rutaBase = Path.GetFullPath(Path.IsPathRooted(ruta) ? ruta : Path.Combine(entorno.ContentRootPath, ruta));
    }

    public async Task<ArchivoGuardado> GuardarAsync(IFormFile archivo, string subcarpeta,
        IReadOnlyCollection<string> extensionesPermitidas, CancellationToken ct = default)
    {
        var lista = string.Join(", ", extensionesPermitidas.Select(e => e.ToUpperInvariant()));
        var mensaje = $"El archivo no es válido. Formatos permitidos: {lista}. Tamaño máximo: 10 MB.";

        if (archivo.Length <= 0 || archivo.Length > TamanoMaximoBytes) throw new ErrorNegocio(mensaje);
        var nombreOriginal = Path.GetFileName(archivo.FileName);
        var extension = Path.GetExtension(nombreOriginal).TrimStart('.').ToLowerInvariant();
        if (extension.Length == 0 || !extensionesPermitidas.Contains(extension)) throw new ErrorNegocio(mensaje);

        var relativa = $"{subcarpeta.Trim('/')}/{Guid.NewGuid():N}.{extension}";
        var fisica = ResolverRuta(relativa);
        Directory.CreateDirectory(Path.GetDirectoryName(fisica)!);
        await using (var destino = File.Create(fisica))
            await archivo.CopyToAsync(destino, ct);

        if (nombreOriginal.Length > 150) nombreOriginal = nombreOriginal[..(150 - extension.Length - 1)] + "." + extension;
        return new ArchivoGuardado(nombreOriginal, extension, archivo.Length, relativa);
    }

    public Stream? Abrir(string rutaRelativa)
    {
        var fisica = ResolverRuta(rutaRelativa);
        return File.Exists(fisica) ? File.OpenRead(fisica) : null;
    }

    public void EliminarSiExiste(string rutaRelativa)
    {
        try
        {
            var fisica = ResolverRuta(rutaRelativa);
            if (File.Exists(fisica)) File.Delete(fisica);
        }
        catch (IOException) { /* limpieza de mejor esfuerzo */ }
    }

    private string ResolverRuta(string relativa)
    {
        var limpia = relativa.TrimStart('/', '\\');
        var completa = Path.GetFullPath(Path.Combine(_rutaBase, limpia));
        if (!completa.StartsWith(_rutaBase + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ErrorNegocio("Ruta de archivo no válida.");
        return completa;
    }
}
