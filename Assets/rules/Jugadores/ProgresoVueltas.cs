public enum ResultadoCompletarVuelta
{
    FaltanRespuestas,
    VueltaCompletada,
    JuegoCompletado
}

/// <summary>
/// Ronda actual y respuestas del jugador. Decide si puede completar una vuelta.
/// </summary>
public class ProgresoVueltas
{
    private readonly ConfiguracionPartida configuracion;

    public int RondaActual { get; private set; } = 1;
    public int RespuestasCorrectas { get; private set; }
    public int RespuestasTotales { get; private set; }
    public bool DebeRepetirPreguntas { get; private set; }

    public ProgresoVueltas(ConfiguracionPartida configuracion)
    {
        this.configuracion = configuracion;
    }

    public int ObtenerObjetivo()
    {
        return configuracion.ObtenerObjetivoDeVuelta(RondaActual);
    }

    public bool TieneRespuestasNecesarias()
    {
        return RespuestasCorrectas >= ObtenerObjetivo();
    }

    public int ObtenerFaltantes()
    {
        int faltantes = ObtenerObjetivo() - RespuestasCorrectas;
        return faltantes < 0 ? 0 : faltantes;
    }

    public void RegistrarRespuesta(bool esCorrecta)
    {
        RespuestasTotales++;

        if (esCorrecta)
        {
            RespuestasCorrectas++;
        }
    }

    public void RegistrarRespuestaPorMinijuego()
    {
        RespuestasCorrectas++;
        RespuestasTotales++;

        // Si ya debia repetir preguntas, puede que ahora cumpla el objetivo.
        if (TieneRespuestasNecesarias())
        {
            DebeRepetirPreguntas = false;
        }
    }

    public ResultadoCompletarVuelta IntentarCompletar()
    {
        if (!TieneRespuestasNecesarias())
        {
            DebeRepetirPreguntas = true;
            return ResultadoCompletarVuelta.FaltanRespuestas;
        }

        DebeRepetirPreguntas = false;

        if (configuracion.EsUltimaVuelta(RondaActual))
        {
            return ResultadoCompletarVuelta.JuegoCompletado;
        }

        RondaActual++;
        RespuestasCorrectas = 0;
        RespuestasTotales = 0;

        return ResultadoCompletarVuelta.VueltaCompletada;
    }
}
