namespace Comedor.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string contrasena);
    bool Verificar(string contrasena, string hashGuardado);
}
