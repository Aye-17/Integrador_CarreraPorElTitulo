using System.Collections.Generic;

/// <summary>
/// Flujo completo de una partida local: turnos, dado, movimiento, casilleros y vueltas.
/// C# puro: no usa nada del motor. Todo lo visual pasa por IPartidaVista.
/// </summary>
public class ControladorPartida
{
    private const float PausaTrasMovimiento = 1.0f;

    private readonly Tablero tablero;
    private readonly List<Jugador> jugadores = new List<Jugador>();
    private readonly GestorVueltas gestorVueltas;
    private readonly IPartidaVista vista;
    private readonly IGeneradorAleatorio azar;
    private readonly SistemaIntercambio intercambio;
    private readonly SistemaEventosGlobales eventos = new SistemaEventosGlobales();

    private int jugadorActual;
    private bool dadoTiradoEsteTurno;

    public TipoEventoGlobal EventoGlobalActivo => eventos.Activo;

    public bool EsperandoRespuesta { get; private set; }
    public bool JuegoTerminado { get; private set; }
    public Jugador Ganador { get; private set; }

    public ControladorPartida(
        Tablero tablero,
        ConfiguracionPartida configuracion,
        IPartidaVista vista,
        IGeneradorAleatorio azar,
        int cantidadJugadores)
    {
        this.tablero = tablero;
        this.vista = vista;
        this.azar = azar;
        gestorVueltas = new GestorVueltas(configuracion);
        intercambio = new SistemaIntercambio(tablero.Cantidad);

        for (int i = 0; i < cantidadJugadores; i++)
        {
            jugadores.Add(new Jugador(i + 1, NombresJugadores.Todos[i], configuracion));
        }
    }

    public Jugador ObtenerJugador(int indice)
    {
        if (indice < 0 || indice >= jugadores.Count) return null;
        return jugadores[indice];
    }

    public Jugador ObtenerJugadorActual()
    {
        return ObtenerJugador(jugadorActual);
    }

    public void Iniciar()
    {
        vista.MostrarTurno(jugadorActual);
    }

    // ---------------------------------------------------------------- DADO

    public void TirarDado()
    {
        if (JuegoTerminado || EsperandoRespuesta || dadoTiradoEsteTurno) return;

        Jugador jugador = jugadores[jugadorActual];
        bool estaEnBiblioteca = jugador.EstaEnBiblioteca;

        if (!estaEnBiblioteca && jugador.DebeRepetirPreguntas)
        {
            EsperandoRespuesta = true;
            if (!vista.MostrarPreguntaRepetida(jugador))
            {
                EsperandoRespuesta = false;
            }
            return;
        }

        if (!estaEnBiblioteca && jugador.EstaPenalizado())
        {
            jugador.CumplirPenalizacion();
            SiguienteTurno();
            return;
        }

        dadoTiradoEsteTurno = true;
        int resultado = azar.Entre(ReglasJuego.DadoMinimo, ReglasJuego.DadoMaximo + 1);
        jugador.RegistrarTirada(resultado);

        if (estaEnBiblioteca && !jugador.RegistrarIntentoDeSalirBiblioteca(resultado))
        {
            EsperandoRespuesta = true;
            vista.LanzarDado(jugadorActual, resultado, () =>
            {
                EsperandoRespuesta = false;
                vista.MostrarIntentoBiblioteca(jugador, resultado);
                SiguienteTurno();
            });
            return;
        }

        EsperandoRespuesta = true;
        vista.LanzarDado(jugadorActual, resultado, () =>
        {
            EsperandoRespuesta = false;
            ContinuarMovimiento(jugador, eventos.AjustarMovimiento(resultado));
        });
    }

    // ----------------------------------------------------------- MOVIMIENTO

    private void ContinuarMovimiento(Jugador jugador, int resultado)
    {
        int ultimaPosicion = tablero.Cantidad - 1;

        if (jugador.PosicionActualId + resultado >= ultimaPosicion)
        {
            jugador.EstablecerPosicion(ultimaPosicion);
            vista.MoverFicha(jugadorActual, ultimaPosicion, () =>
            {
                vista.Pausa(PausaTrasMovimiento, () => ResolverLlegadaMeta(jugador));
            });
            return;
        }

        jugador.Moverse(resultado, tablero.Cantidad);
        vista.MoverFicha(jugadorActual, jugador.PosicionActualId, () =>
        {
            vista.Pausa(PausaTrasMovimiento, () => ProcesarCasillero(jugador));
        });
    }

    private void ResolverLlegadaMeta(Jugador jugador)
    {
        ResultadoVuelta resultado = gestorVueltas.ResolverLlegadaMeta(jugador);

        if (resultado == ResultadoVuelta.Gano)
        {
            FinalizarJuego(jugador);
            return;
        }

        if (resultado != ResultadoVuelta.NecesitaPreguntas)
        {
            vista.MoverFicha(jugadorActual, jugador.PosicionActualId, null);
        }

        SiguienteTurno();
    }

    // ----------------------------------------------------------- CASILLEROS

    private void ProcesarCasillero(Jugador jugador)
    {
        CasilleroBase casillero = tablero.ObtenerCasillero(jugador.PosicionActualId);

        if (casillero == null)
        {
            SiguienteTurno();
            return;
        }

        casillero.EjecutarEfecto(jugador);

        if (casillero.Tipo == TipoCasillero.EfectoEspecial)
        {
            AplicarEfectoEspecial(jugador, casillero as CasilleroEspecial);
        }

        if (casillero is CasilleroEnviarBiblioteca)
        {
            EnviarABiblioteca(jugador);
            return;
        }

        if (casillero.Tipo == TipoCasillero.Pregunta ||
            casillero.Tipo == TipoCasillero.PreguntaJuego)
        {
            EsperandoRespuesta = true;
            if (!vista.MostrarPregunta(jugador, casillero.Tipo))
            {
                EsperandoRespuesta = false;
                SiguienteTurno();
            }
            return;
        }

        if (casillero.Tipo == TipoCasillero.Juego)
        {
            EsperandoRespuesta = true;
            if (!vista.IniciarMinijuego(jugador))
            {
                EsperandoRespuesta = false;
                SiguienteTurno();
            }
            return;
        }

        SiguienteTurno();
    }

    private void AplicarEfectoEspecial(Jugador jugador, CasilleroEspecial especial)
    {
        if (jugador.PosicionActualId < 0) jugador.EstablecerPosicion(0);
        if (jugador.PosicionActualId >= tablero.Cantidad) jugador.EstablecerPosicion(tablero.Cantidad - 1);

        vista.MoverFicha(jugadorActual, jugador.PosicionActualId, null);

        if (especial == null) return;

        if (especial.UltimoEfectoFuePenalizacion)
        {
            vista.MostrarPenalizacion(jugador);
        }
        else if (especial.UltimoMovimiento != 0)
        {
            vista.MostrarMovimientoEspecial(jugador, especial.UltimoMovimiento);
        }
    }

    private void EnviarABiblioteca(Jugador jugador)
    {
        EsperandoRespuesta = true;
        vista.MoverFicha(jugadorActual, jugador.PosicionActualId, () =>
        {
            vista.MostrarCartelIrABiblioteca(() =>
            {
                EsperandoRespuesta = false;
                SiguienteTurno();
            });
        });
    }

    // ------------------------------------------------------------- RESPUESTAS

    public void ProcesarRespuestaPregunta(Jugador jugador, bool esCorrecta)
    {
        if (jugador == null) return;

        vista.MostrarResultado(jugador, esCorrecta);
        ReanudarTurno();
    }

    /// <summary>El ganador del minijuego suma una respuesta correcta.</summary>
    public void RegistrarGanadorMinijuego(Jugador ganador)
    {
        ganador?.SumarRespuestaPorMinijuego();
    }

    // ------------------------------------------------------------ Intercambio

    /// <summary>Solo antes de tirar el dado, en el turno propio.</summary>
    public bool PuedeUsarIntercambio()
    {
        if (JuegoTerminado || EsperandoRespuesta || dadoTiradoEsteTurno) return false;
        return intercambio.PuedeUsar(ObtenerJugadorActual());
    }

    public int UsosDeIntercambioRestantes(Jugador jugador)
    {
        return intercambio.UsosRestantes(jugador);
    }

    public ResultadoIntercambio UsarIntercambio(int indiceObjetivo)
    {
        if (JuegoTerminado || EsperandoRespuesta || dadoTiradoEsteTurno)
            return ResultadoIntercambio.NoEsMomento;

        Jugador solicitante = ObtenerJugadorActual();
        Jugador objetivo = ObtenerJugador(indiceObjetivo);

        ResultadoIntercambio resultado = intercambio.Intercambiar(solicitante, objetivo);

        if (resultado == ResultadoIntercambio.Realizado)
        {
            vista.ColocarFicha(jugadores.IndexOf(solicitante), solicitante.PosicionActualId);
            vista.ColocarFicha(indiceObjetivo, objetivo.PosicionActualId);
        }

        return resultado;
    }

    /// <summary>Tambien lo usa el minijuego al terminar.</summary>
    public void ReanudarTurno()
    {
        if (JuegoTerminado) return;

        EsperandoRespuesta = false;
        Jugador jugador = jugadores[jugadorActual];

        bool estaEnLaUltimaCasilla = jugador.PosicionActualId >= tablero.Cantidad - 1;

        if (jugador.DebeRepetirPreguntas || estaEnLaUltimaCasilla)
        {
            ResolverLlegadaMeta(jugador);
            return;
        }

        SiguienteTurno();
    }

    // ------------------------------------------------------------------ TURNOS

    private void SiguienteTurno()
    {
        if (JuegoTerminado) return;

        dadoTiradoEsteTurno = false;
        jugadorActual = (jugadorActual + 1) % jugadores.Count;
        eventos.AlCambiarTurno(jugadorActual);

        vista.MostrarTurno(jugadorActual);
    }

    private void FinalizarJuego(Jugador ganador)
    {
        JuegoTerminado = true;
        Ganador = ganador;
        ganador.MarcarComoGanador();
        EsperandoRespuesta = false;

        vista.MostrarVictoria(ganador);
    }
}
