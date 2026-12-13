using System;

/// <summary>
/// Un jugador: identidad, posicion, penalizacion y estado.
/// Delega el progreso de vueltas y la biblioteca en clases propias.
/// La API publica es la misma que antes.
/// </summary>
public class Jugador
{
    private readonly ProgresoVueltas progreso;
    private readonly EstadoBiblioteca biblioteca = new EstadoBiblioteca();

    public int Id { get; private set; }
    public string Nombre { get; private set; }
    public int PosicionActualId { get; private set; }
    public string Estado { get; private set; }
    public bool TienePenalizacion { get; private set; }
    public bool Gano { get; private set; }

    // Biblioteca
    public bool EstaEnBiblioteca => biblioteca.EstaEnBiblioteca;
    public int IntentosDeSalirBiblioteca => biblioteca.Intentos;

    // Progreso
    public int RondaActual => progreso.RondaActual;
    public int RespuestasCorrectas => progreso.RespuestasCorrectas;
    public int RespuestasTotales => progreso.RespuestasTotales;
    public bool DebeRepetirPreguntas => progreso.DebeRepetirPreguntas;

    public Jugador(
        int id,
        string nombre,
        ConfiguracionPartida configuracionPartida,
        int posicionInicialId = 0)
    {
        Id = id;
        Nombre = nombre;
        PosicionActualId = posicionInicialId;
        progreso = new ProgresoVueltas(configuracionPartida);
        Estado = EstadosJugador.EsperandoTurno;
    }

    // ---------------------------------------------------------- Penalizacion

    public bool EstaPenalizado()
    {
        return TienePenalizacion;
    }

    public void AplicarPenalizacion()
    {
        TienePenalizacion = true;
        Estado = EstadosJugador.Penalizado;
    }

    public void CumplirPenalizacion()
    {
        TienePenalizacion = false;
        Estado = EstadosJugador.EsperandoTurno;
    }

    // ------------------------------------------------------------ Biblioteca

    public void EnviarABiblioteca(int posicionBibliotecaId)
    {
        if (posicionBibliotecaId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(posicionBibliotecaId));
        }

        EstablecerPosicion(posicionBibliotecaId);
        TienePenalizacion = false;
        biblioteca.Ingresar();
        Estado = EstadosJugador.EnBiblioteca;
    }

    public bool RegistrarIntentoDeSalirBiblioteca(int resultadoDado)
    {
        bool sale = biblioteca.RegistrarIntento(resultadoDado);

        Estado = sale
            ? EstadosJugador.SalioDeBiblioteca
            : EstadosJugador.BibliotecaConIntentos(
                biblioteca.Intentos,
                ReglasJuego.MaximoIntentosBiblioteca);

        return sale;
    }

    // ------------------------------------------------------------ Movimiento

    public void RegistrarTirada(int resultado)
    {
        if (!ReglasJuego.DadoEsValido(resultado))
        {
            throw new ArgumentException("El resultado del dado debe estar entre 1 y 6.");
        }

        Estado = EstadosJugador.LanzoDado(resultado);
    }

    public void Moverse(int casillerosAMover, int totalCasillerosTablero)
    {
        if (casillerosAMover <= 0 || totalCasillerosTablero <= 0) return;

        int ultimaPosicion = totalCasillerosTablero - 1;
        PosicionActualId = Math.Min(PosicionActualId + casillerosAMover, ultimaPosicion);

        Estado = EstadosJugador.EnCasillero(PosicionActualId);
    }

    public void EstablecerPosicion(int nuevaPosicion)
    {
        PosicionActualId = Math.Max(nuevaPosicion, 0);
        Estado = EstadosJugador.EnCasillero(PosicionActualId);
    }

    public void MoverInstantanio(int deltaCasilleros)
    {
        EstablecerPosicion(PosicionActualId + deltaCasilleros);
    }

    // ------------------------------------------------------------- Preguntas

    public bool ResponderPregunta(int opcionSeleccionada, int opcionCorrecta)
    {
        bool esCorrecta = opcionSeleccionada == opcionCorrecta;

        progreso.RegistrarRespuesta(esCorrecta);

        Estado = esCorrecta
            ? EstadosJugador.RespondioCorrectamente
            : EstadosJugador.RespondioIncorrectamente;

        return esCorrecta;
    }

    /// <summary>Victoria obtenida mediante el minijuego.</summary>
    public void SumarRespuestaPorMinijuego()
    {
        progreso.RegistrarRespuestaPorMinijuego();
        Estado = EstadosJugador.GanoMinijuego;
    }

    // ---------------------------------------------------------------- Vueltas

    public int ObtenerObjetivoDeRonda()
    {
        return progreso.ObtenerObjetivo();
    }

    public bool TieneRespuestasNecesarias()
    {
        return progreso.TieneRespuestasNecesarias();
    }

    public int ObtenerRespuestasFaltantes()
    {
        return progreso.ObtenerFaltantes();
    }

    public bool IntentarCompletarVuelta()
    {
        ResultadoCompletarVuelta resultado = progreso.IntentarCompletar();

        switch (resultado)
        {
            case ResultadoCompletarVuelta.FaltanRespuestas:
                return false;

            case ResultadoCompletarVuelta.VueltaCompletada:
                PosicionActualId = 0;
                Estado = EstadosJugador.ComenzandoVuelta(progreso.RondaActual);
                return true;

            default:
                return true;
        }
    }

    public void MarcarComoGanador()
    {
        Gano = true;
        Estado = EstadosJugador.GanoElJuego;
    }
}
