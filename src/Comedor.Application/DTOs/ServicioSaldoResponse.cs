namespace Comedor.Application.DTOs;

public sealed class ServicioSaldoResponse
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int? ReservaMinima { get; set; }
    public int Disponibles { get; set; }
}
