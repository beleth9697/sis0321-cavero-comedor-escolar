using System.Security.Cryptography;
using Comedor.Application.Interfaces;

namespace Comedor.Infrastructure.Security;

/// <summary>
/// PBKDF2-HMAC-SHA256 con sal aleatoria e iteraciones configurables.
/// El formato almacenado es: pbkdf2-sha256$iteraciones$sal$hash (Base64).
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const string Prefijo = "pbkdf2-sha256";
    private const int Iteraciones = 210_000;
    private const int LongitudSal = 16;
    private const int LongitudHash = 32;

    public string Hash(string contrasena)
    {
        ArgumentException.ThrowIfNullOrEmpty(contrasena);

        var sal = RandomNumberGenerator.GetBytes(LongitudSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            contrasena,
            sal,
            Iteraciones,
            HashAlgorithmName.SHA256,
            LongitudHash);

        return string.Join(
            '$',
            Prefijo,
            Iteraciones.ToString(),
            Convert.ToBase64String(sal),
            Convert.ToBase64String(hash));
    }

    public bool Verificar(string contrasena, string hashGuardado)
    {
        if (string.IsNullOrEmpty(contrasena) || string.IsNullOrEmpty(hashGuardado))
            return false;

        var partes = hashGuardado.Split('$');

        if (partes.Length != 4
            || partes[0] != Prefijo
            || !int.TryParse(partes[1], out var iteraciones)
            || iteraciones <= 0)
        {
            return false;
        }

        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);

            var calculado = Rfc2898DeriveBytes.Pbkdf2(
                contrasena,
                sal,
                iteraciones,
                HashAlgorithmName.SHA256,
                esperado.Length);

            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
