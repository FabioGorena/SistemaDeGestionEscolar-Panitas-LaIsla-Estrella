using System.IO.Compression;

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
        if (!CoincideFormato(archivo, extension)) throw new ErrorNegocio(mensaje);

        var relativa = $"{subcarpeta.Trim('/')}/{Guid.NewGuid():N}.{extension}";
        var fisica = ResolverRuta(relativa);
        Directory.CreateDirectory(Path.GetDirectoryName(fisica)!);
        try
        {
            await using var destino = new FileStream(fisica, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await archivo.CopyToAsync(destino, ct);
        }
        catch
        {
            EliminarSiExiste(relativa);
            throw;
        }

        if (nombreOriginal.Length > 150) nombreOriginal = nombreOriginal[..(150 - extension.Length - 1)] + "." + extension;
        return new ArchivoGuardado(nombreOriginal, extension, archivo.Length, relativa);
    }

    public Stream? Abrir(string rutaRelativa)
    {
        var fisica = ResolverRuta(rutaRelativa);
        try { return File.OpenRead(fisica); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private static bool CoincideFormato(IFormFile archivo, string extension)
    {
        using var entrada = archivo.OpenReadStream();
        if (extension == "docx")
        {
            try
            {
                using var zip = new ZipArchive(entrada, ZipArchiveMode.Read);
                return zip.GetEntry("[Content_Types].xml") is { Length: > 0 }
                    && zip.GetEntry("word/document.xml") is { Length: > 0 };
            }
            catch (InvalidDataException) { return false; }
        }

        Span<byte> buffer = stackalloc byte[8];
        var cabecera = buffer[..entrada.ReadAtLeast(buffer, buffer.Length, false)];
        return extension switch
        {
            "pdf" => cabecera.StartsWith("%PDF-"u8),
            "jpg" or "jpeg" => cabecera.StartsWith(new byte[] { 0xff, 0xd8, 0xff }),
            "png" => cabecera.SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            _ => false
        };
    }

    public void EliminarSiExiste(string rutaRelativa)
    {
        try
        {
            var fisica = ResolverRuta(rutaRelativa);
            if (File.Exists(fisica)) File.Delete(fisica);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* limpieza de mejor esfuerzo */ }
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
