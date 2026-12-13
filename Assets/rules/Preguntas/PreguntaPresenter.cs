using System;

/// <summary>
/// Elige una pregunta al azar, la muestra y procesa la respuesta del jugador.
/// </summary>
public class PreguntaPresenter
{
    private readonly IPreguntaView vista;
    private readonly BancoPreguntas banco;
    private readonly Random aleatorio = new Random();

    private Jugador jugadorActual;
    private PreguntaData preguntaActual;

    public event Action<Jugador, bool> RespuestaProcesada;

    public PreguntaPresenter(IPreguntaView vistaPregunta, BancoPreguntas bancoPreguntas)
    {
        vista = vistaPregunta;
        banco = bancoPreguntas;

        vista.OpcionSeleccionada += ProcesarRespuesta;
    }

    /// <returns>false si no habia preguntas para mostrar.</returns>
    public bool MostrarPregunta(Jugador jugador)
    {
        if (banco == null) return false;

        return MostrarPregunta(jugador, banco.preguntas);
    }

    /// <returns>false si no habia preguntas para mostrar.</returns>
    public bool MostrarPregunta(Jugador jugador, PreguntaData[] preguntas)
    {
        if (preguntas == null || preguntas.Length == 0) return false;

        jugadorActual = jugador;
        preguntaActual = preguntas[aleatorio.Next(preguntas.Length)];

        vista.MostrarPreguntaEnPantalla(preguntaActual);
        return true;
    }

    private void ProcesarRespuesta(int opcionSeleccionada)
    {
        if (jugadorActual == null || preguntaActual == null) return;

        bool esCorrecta = jugadorActual.ResponderPregunta(
            opcionSeleccionada,
            preguntaActual.indiceCorrecta);

        Jugador jugadorQueRespondio = jugadorActual;

        jugadorActual = null;
        preguntaActual = null;

        vista.OcultarPregunta();

        RespuestaProcesada?.Invoke(jugadorQueRespondio, esCorrecta);
    }
}
