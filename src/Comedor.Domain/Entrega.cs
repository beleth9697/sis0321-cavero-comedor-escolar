namespace Comedor.Domain;

public sealed class Entrega
{
    public long Id { get; set; }
    public long ServicioId { get; set; }
    public DateOnly Fecha { get; set; }
    public int Raciones { get; set; }
}
