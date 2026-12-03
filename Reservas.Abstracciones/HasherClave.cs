using System.Security.Cryptography;

namespace Reservas.Abstracciones;

/// <summary>Hash de contraseñas con PBKDF2-SHA256 y salt aleatorio por contraseña.</summary>
public static class HasherClave
{
    private const int TamanoSalt = 16;
    private const int TamanoHash = 32;
    private const int Iteraciones = 100_000;

    public static string Hashear(string clave)
    {
        var salt = RandomNumberGenerator.GetBytes(TamanoSalt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(clave, salt, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
        return $"{Iteraciones}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verificar(string clave, string almacenado)
    {
        var partes = almacenado.Split('.');
        if (partes.Length != 3 || !int.TryParse(partes[0], out var iteraciones) || iteraciones <= 0)
            return false;

        byte[] salt, hashEsperado;
        try
        {
            salt = Convert.FromBase64String(partes[1]);
            hashEsperado = Convert.FromBase64String(partes[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        var hashCalculado = Rfc2898DeriveBytes.Pbkdf2(clave, salt, iteraciones, HashAlgorithmName.SHA256, hashEsperado.Length);
        return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
    }
}
