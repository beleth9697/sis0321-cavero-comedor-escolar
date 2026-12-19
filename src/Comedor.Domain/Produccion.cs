namespace Comedor.Domain;

public sealed class Produccion
{
    public long Id { get; set; }
    public long ServicioId { get; set; }
    public DateOnly Fecha { get; set; }
    public int Raciones { get; set; }
}
