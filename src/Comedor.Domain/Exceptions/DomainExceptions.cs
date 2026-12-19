namespace Comedor.Domain.Exceptions;

public class ValidacionException : Exception
{
    public ValidacionException(string message) : base(message) { }
}

public class NoEncontradoException : Exception
{
    public NoEncontradoException(string message) : base(message) { }
}

public class ConflictoException : Exception
{
    public ConflictoException(string message) : base(message) { }
}

public class NoAutorizadoException : Exception
{
    public NoAutorizadoException(string message) : base(message) { }
}

public class SaldoInsuficienteException : Exception
{
    public int Disponibles { get; }
    public int Solicitadas { get; }

    public SaldoInsuficienteException(int disponibles, int solicitadas)
        : base($"Disponibles: {disponibles}; solicitadas: {solicitadas}")
    {
        Disponibles = disponibles;
        Solicitadas = solicitadas;
    }
}
