namespace Comedor.Domain;

public sealed class Usuario
{
    public long Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Rol { get; set; } = Roles.Encargado;
    public bool Activo { get; set; }
    public DateTime CreadoEn { get; set; }
}
