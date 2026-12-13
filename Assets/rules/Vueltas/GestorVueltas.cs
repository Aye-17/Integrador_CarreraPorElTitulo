/// <summary>
/// Decide que pasa cuando un jugador llega a la meta.
/// </summary>
public class GestorVueltas
{
    private readonly ConfiguracionPartida configuracion;

    public GestorVueltas(ConfiguracionPartida configuracionPartida)
    {
        configuracion = configuracionPartida;
    }

    public ResultadoVuelta ResolverLlegadaMeta(Jugador jugador)
    {
        int rondaAntes = jugador.RondaActual;

        if (!jugador.IntentarCompletarVuelta())
        {
            return ResultadoVuelta.NecesitaPreguntas;
        }

        return configuracion.EsUltimaVuelta(rondaAntes)
            ? ResultadoVuelta.Gano
            : ResultadoVuelta.AvanzoDeVuelta;
    }
}
