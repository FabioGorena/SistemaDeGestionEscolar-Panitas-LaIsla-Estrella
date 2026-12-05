using Estrella.Application.Acceso;
using Microsoft.AspNetCore.Identity;

namespace Estrella.Web.Seguridad;

internal sealed class HashContrasenas(IPasswordHasher<IdentidadEstrella> hasher) : IHashContrasenas
{
    public string Crear(IdentidadEstrella identidad, string contrasena) => hasher.HashPassword(identidad, contrasena);

    public bool Verificar(IdentidadEstrella identidad, string hash, string contrasena)
    {
        if (string.IsNullOrEmpty(hash) || hash == "HASH_SIMULADO")
            return false;

        try
        {
            return hasher.VerifyHashedPassword(identidad, hash, contrasena) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
