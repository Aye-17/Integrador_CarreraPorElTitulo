/// <summary>Sala en la que esta jugando este cliente.</summary>
public static class SesionRedCliente
{
    public static string IdSalaActual { get; private set; }

    public static void EstablecerSala(string idSala)
    {
        IdSalaActual = idSala;
    }
}
