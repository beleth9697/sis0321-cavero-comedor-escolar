namespace Comedor.Domain;

public sealed class Servicio
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int? ReservaMinima { get; set; }
}
