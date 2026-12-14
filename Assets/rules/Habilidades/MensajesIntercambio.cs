/// <summary>Textos del intercambio. Sin dependencias del motor.</summary>
public static class MensajesIntercambio
{
    public static string Describir(ResultadoIntercambio resultado)
    {
        switch (resultado)
        {
            case ResultadoIntercambio.Realizado: return "Intercambio realizado.";
            case ResultadoIntercambio.NoEsMomento: return "Solo puedes intercambiar antes de tirar el dado.";
            case ResultadoIntercambio.YaUtilizado: return "Ya usaste tu intercambio.";
            case ResultadoIntercambio.ObjetivoInvalido: return "Elige a otro jugador.";
            case ResultadoIntercambio.MismaPosicion: return "Ambos estan en el mismo casillero.";
            case ResultadoIntercambio.EnBiblioteca: return "No se puede intercambiar con alguien en la biblioteca.";
            case ResultadoIntercambio.EnMeta: return "No se puede intercambiar con quien esta en la meta.";
            default: return "Intercambio no disponible.";
        }
    }

    public static string Realizado(string solicitante, string objetivo)
    {
        return solicitante + " intercambió su posición con " + objetivo + ".";
    }
}
