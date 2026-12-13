/// <summary>
/// Textos del estado del jugador. Antes estaban dentro de la logica.
/// </summary>
public static class EstadosJugador
{
    public const string EsperandoTurno = "Esperando Turno";
    public const string Penalizado = "Penalizado";
    public const string EnBiblioteca = "En la biblioteca";
    public const string SalioDeBiblioteca = "Salió de la biblioteca";
    public const string RespondioCorrectamente = "Respondió Correctamente";
    public const string RespondioIncorrectamente = "Respondió Incorrectamente";
    public const string GanoMinijuego = "Ganó el minijuego y obtuvo una respuesta";
    public const string GanoElJuego = "¡GANÓ EL JUEGO!";

    public static string LanzoDado(int resultado)
    {
        return $"Lanzó un {resultado}";
    }

    public static string EnCasillero(int posicionId)
    {
        return $"En casillero {posicionId + 1}";
    }

    public static string BibliotecaConIntentos(int intentos, int maximo)
    {
        return $"En la biblioteca ({intentos}/{maximo} intentos)";
    }

    public static string ComenzandoVuelta(int ronda)
    {
        return $"Comenzando la vuelta {ronda}";
    }
}

