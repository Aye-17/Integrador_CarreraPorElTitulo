using System;
using System.Collections.Generic;

/// <summary>
/// Partida multijugador. El servidor es la unica autoridad: recibe pedidos
/// de los clientes y devuelve eventos que describen lo que paso.
/// C# puro: los mensajes de diagnostico salen por IRegistro.
/// </summary>
public class PartidaServidor
{
    private readonly GestorVueltas gestorVueltas;
    private readonly Tablero tablero;
    private readonly SistemaIntercambio intercambio;
    private readonly SistemaEventosGlobales eventos = new SistemaEventosGlobales();
    private bool cambioEventoGlobalPendiente;
    private readonly List<Jugador> jugadores = new List<Jugador>();
    private readonly List<ulong> clientIds = new List<ulong>();
    private readonly Dictionary<ulong, int> indiceJugadorPorClientId = new Dictionary<ulong, int>();

    private readonly IReadOnlyList<PreguntaData> bancoPreguntas;
    private readonly IReadOnlyList<PreguntaData> bancoPreguntasJuegos;
    private readonly IRegistro registro;
    private readonly Random random = new Random();

    private PreguntaData preguntaActiva;
    private int indiceJugadorActual;

    public FasePartidaServidor Fase { get; private set; }
    public IReadOnlyList<Jugador> Jugadores => jugadores;
    public TipoEventoGlobal EventoGlobalActivo => eventos.Activo;

    /// <summary>True una sola vez despues de que el evento global cambio (empezo o termino).</summary>
    public bool TomarCambioEventoGlobal()
    {
        bool cambio = cambioEventoGlobalPendiente;
        cambioEventoGlobalPendiente = false;
        return cambio;
    }

    public ulong ClientIdDelTurno => clientIds[indiceJugadorActual];

    public PartidaServidor(
        ConfiguracionPartida configuracionPartida,
        IReadOnlyList<ulong> idsDeClientes,
        IReadOnlyList<PreguntaData> preguntas,
        int cantidadCasilleros,
        IRegistro registro = null)
        : this(
            configuracionPartida,
            idsDeClientes,
            preguntas,
            preguntas,
            cantidadCasilleros,
            registro)
    {
    }

    public PartidaServidor(
        ConfiguracionPartida configuracionPartida,
        IReadOnlyList<ulong> idsDeClientes,
        IReadOnlyList<PreguntaData> preguntas,
        IReadOnlyList<PreguntaData> preguntasJuegos,
        int cantidadCasilleros,
        IRegistro registro = null)
    {
        if (configuracionPartida == null)
            throw new ArgumentNullException(nameof(configuracionPartida));

        if (idsDeClientes == null ||
            idsDeClientes.Count < ReglasJuego.MinimoJugadores ||
            idsDeClientes.Count > ReglasJuego.MaximoJugadores)
        {
            throw new ArgumentException(
                $"La partida debe tener entre {ReglasJuego.MinimoJugadores} " +
                $"y {ReglasJuego.MaximoJugadores} jugadores.");
        }

        if (preguntas == null || preguntas.Count == 0)
            throw new ArgumentException("La partida requiere al menos una pregunta.");

        if (preguntasJuegos == null || preguntasJuegos.Count == 0)
            throw new ArgumentException("La partida requiere al menos una pregunta de juegos.");

        if (cantidadCasilleros <= 1)
            throw new ArgumentException("El tablero debe tener al menos 2 casilleros.");

        this.registro = registro ?? new RegistroNulo();
        bancoPreguntas = preguntas;
        bancoPreguntasJuegos = preguntasJuegos;

        gestorVueltas = new GestorVueltas(configuracionPartida);
        tablero = Tablero.Crear(cantidadCasilleros);
        intercambio = new SistemaIntercambio(tablero.Cantidad);

        for (int i = 0; i < idsDeClientes.Count; i++)
        {
            ulong clientId = idsDeClientes[i];

            jugadores.Add(new Jugador(i + 1, $"Jugador {i + 1}", configuracionPartida));
            clientIds.Add(clientId);
            indiceJugadorPorClientId.Add(clientId, i);
        }

        indiceJugadorActual = 0;
        Fase = FasePartidaServidor.EsperandoDado;

        this.registro.Info(
            $"[PARTIDA SERVIDOR] Partida creada. " +
            $"Jugadores: {jugadores.Count}. Casilleros: {tablero.Cantidad}");
    }

    // ------------------------------------------------------------ Consultas

    public PreguntaVisible ObtenerPreguntaPendiente()
    {
        return preguntaActiva == null
            ? null
            : PreguntaVisible.CrearDesde(preguntaActiva);
    }

    public EventoPartidaServidor ObtenerEstadoActual()
    {
        if (Fase == FasePartidaServidor.EsperandoRespuesta && preguntaActiva != null)
        {
            return EventoPartidaServidor.CrearPregunta(
                "Hay una pregunta pendiente.",
                ClientIdDelTurno,
                PreguntaVisible.CrearDesde(preguntaActiva),
                EstaEnCasilleroPreguntaJuego(jugadores[indiceJugadorActual]));
        }

        if (Fase == FasePartidaServidor.Terminada)
        {
            return EventoPartidaServidor.Crear(
                TipoEventoPartida.Victoria, "La partida terminó.", 0, ClientIdDelTurno);
        }

        return EventoPartidaServidor.Crear(
            TipoEventoPartida.TurnoCambiado, "Estado de partida actualizado.", 0, ClientIdDelTurno);
    }

    // ----------------------------------------------------------------- Dado

    public EventoPartidaServidor SolicitarTirarDado(ulong clientId)
    {
        registro.Info(
            $"[PARTIDA SERVIDOR] Solicitud de dado. Cliente: {clientId}. " +
            $"Turno actual: {ClientIdDelTurno}. Fase: {Fase}");

        if (Fase != FasePartidaServidor.EsperandoDado)
        {
            return EventoPartidaServidor.AccionInvalida(
                "No es momento de tirar el dado.", ClientIdDelTurno);
        }

        if (clientId != ClientIdDelTurno)
        {
            return EventoPartidaServidor.AccionInvalida("No es tu turno.", ClientIdDelTurno);
        }

        Jugador jugador = jugadores[indiceJugadorActual];
        int resultadoDado;

        if (jugador.EstaEnBiblioteca)
        {
            resultadoDado = TirarDado(jugador);

            if (!jugador.RegistrarIntentoDeSalirBiblioteca(resultadoDado))
            {
                CambiarTurno();

                return EventoPartidaServidor.Crear(
                    TipoEventoPartida.TurnoCambiado,
                    $"{jugador.Nombre} no sacó un {ReglasJuego.ResultadoQueLiberaDeBiblioteca} " +
                    $"y pierde el turno " +
                    $"({jugador.IntentosDeSalirBiblioteca}/{ReglasJuego.MaximoIntentosBiblioteca}).",
                    resultadoDado,
                    ClientIdDelTurno);
            }
        }
        else if (jugador.DebeRepetirPreguntas)
        {
            return PrepararPregunta(jugador, bancoPreguntas);
        }
        else if (jugador.EstaPenalizado())
        {
            jugador.CumplirPenalizacion();
            CambiarTurno();

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.TurnoCambiado,
                $"{jugador.Nombre} perdió su turno.",
                0,
                ClientIdDelTurno);
        }
        else
        {
            resultadoDado = TirarDado(jugador);
        }

        jugador.Moverse(eventos.AjustarMovimiento(resultadoDado), tablero.Cantidad);

        registro.Info(
            $"[PARTIDA SERVIDOR] {jugador.Nombre} avanzó. " +
            $"Dado: {resultadoDado}. Posición: {jugador.PosicionActualId}");

        if (EstaEnLaMeta(jugador))
        {
            return ResolverLlegadaAMeta(jugador, resultadoDado);
        }

        return ResolverCasillero(jugador, resultadoDado);
    }

    private int TirarDado(Jugador jugador)
    {
        int resultado = random.Next(ReglasJuego.DadoMinimo, ReglasJuego.DadoMaximo + 1);
        jugador.RegistrarTirada(resultado);
        return resultado;
    }

    // ------------------------------------------------------------ Respuestas

    public EventoPartidaServidor SolicitarRespuesta(ulong clientId, int opcionSeleccionada)
    {
        registro.Info(
            $"[PARTIDA SERVIDOR] Respuesta recibida. " +
            $"Cliente: {clientId}. Opción: {opcionSeleccionada}");

        if (Fase != FasePartidaServidor.EsperandoRespuesta)
        {
            return EventoPartidaServidor.AccionInvalida(
                "No hay una pregunta pendiente.", ClientIdDelTurno);
        }

        if (clientId != ClientIdDelTurno)
        {
            return EventoPartidaServidor.AccionInvalida(
                "No te corresponde responder.", ClientIdDelTurno);
        }

        bool tiempoAgotado = opcionSeleccionada == ReglasJuego.OpcionTiempoAgotado;

        if (preguntaActiva == null ||
            (!tiempoAgotado &&
             (opcionSeleccionada < 0 || opcionSeleccionada >= preguntaActiva.opciones.Length)))
        {
            return EventoPartidaServidor.AccionInvalida(
                "La opción indicada no es válida.", ClientIdDelTurno);
        }

        Jugador jugador = jugadores[indiceJugadorActual];

        bool respuestaCorrecta = jugador.ResponderPregunta(
            opcionSeleccionada,
            preguntaActiva.indiceCorrecta);

        preguntaActiva = null;

        if (jugador.DebeRepetirPreguntas || EstaEnLaMeta(jugador))
        {
            return ResolverLlegadaAMeta(jugador, 0);
        }

        CambiarTurno();

        return EventoPartidaServidor.Crear(
            TipoEventoPartida.TurnoCambiado,
            respuestaCorrecta
                ? $"{jugador.Nombre} respondió correctamente."
                : $"{jugador.Nombre} respondió incorrectamente.",
            0,
            ClientIdDelTurno);
    }

    private EventoPartidaServidor PrepararPregunta(
        Jugador jugador,
        IReadOnlyList<PreguntaData> preguntas)
    {
        if (preguntas == null || preguntas.Count == 0)
        {
            registro.Error("[PARTIDA SERVIDOR] El banco de preguntas está vacío.");

            return EventoPartidaServidor.AccionInvalida(
                "No hay preguntas disponibles.", ClientIdDelTurno);
        }

        int indicePregunta = random.Next(preguntas.Count);
        preguntaActiva = preguntas[indicePregunta];

        if (preguntaActiva == null)
        {
            registro.Error("[PARTIDA SERVIDOR] La pregunta seleccionada es nula.");

            return EventoPartidaServidor.AccionInvalida(
                "No se pudo cargar la pregunta.", ClientIdDelTurno);
        }

        Fase = FasePartidaServidor.EsperandoRespuesta;

        registro.Info(
            $"[PARTIDA SERVIDOR] Pregunta preparada. " +
            $"Cliente: {ClientIdDelTurno}. Índice: {indicePregunta}");

        return EventoPartidaServidor.CrearPregunta(
            $"{jugador.Nombre} debe responder una pregunta.",
            ClientIdDelTurno,
            PreguntaVisible.CrearDesde(preguntaActiva),
            EstaEnCasilleroPreguntaJuego(jugador));
    }

    // ------------------------------------------------------------ Casilleros

    private EventoPartidaServidor ResolverCasillero(Jugador jugador, int resultadoDado)
    {
        CasilleroBase casillero = tablero.ObtenerCasillero(jugador.PosicionActualId);

        if (casillero == null)
        {
            registro.Error("[PARTIDA SERVIDOR] No se encontró el casillero.");

            CambiarTurno();

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.TurnoCambiado,
                "No se encontró el casillero.",
                resultadoDado,
                ClientIdDelTurno);
        }

        registro.Info(
            $"[PARTIDA SERVIDOR] Casillero detectado. " +
            $"ID: {casillero.Id}. Tipo: {casillero.Tipo}");

        casillero.EjecutarEfecto(jugador);

        if (casillero.Tipo == TipoCasillero.EnviarABiblioteca)
        {
            CambiarTurno();

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.TurnoCambiado,
                $"{jugador.Nombre} fue enviado a la biblioteca.",
                resultadoDado,
                ClientIdDelTurno,
                true);
        }

        if (casillero.Tipo == TipoCasillero.EfectoEspecial)
        {
            AjustarPosicionAlTablero(jugador);
            CambiarTurno();

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.DadoLanzado,
                $"{jugador.Nombre} activó un casillero especial.",
                resultadoDado,
                ClientIdDelTurno);
        }

        if (casillero.Tipo == TipoCasillero.Pregunta ||
            casillero.Tipo == TipoCasillero.PreguntaJuego)
        {
            IReadOnlyList<PreguntaData> banco =
                casillero.Tipo == TipoCasillero.PreguntaJuego
                    ? bancoPreguntasJuegos
                    : bancoPreguntas;

            return PrepararPregunta(jugador, banco);
        }

        // El turno queda bloqueado hasta que el servidor resuelva el minijuego.
        if (casillero.Tipo == TipoCasillero.Juego)
        {
            Fase = FasePartidaServidor.EsperandoMinijuego;

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.MinijuegoPendiente,
                $"{jugador.Nombre} cayó en un minijuego. Elegí a un rival para jugar Pong.",
                resultadoDado,
                ClientIdDelTurno);
        }

        // Casillero normal.
        CambiarTurno();

        return EventoPartidaServidor.Crear(
            TipoEventoPartida.DadoLanzado,
            $"{jugador.Nombre} avanzó normalmente.",
            resultadoDado,
            ClientIdDelTurno);
    }

    /// <summary>La vista usa esto para elegir el panel de pregunta de juegos.</summary>
    private bool EstaEnCasilleroPreguntaJuego(Jugador jugador)
    {
        CasilleroBase casillero = tablero.ObtenerCasillero(jugador.PosicionActualId);
        return casillero != null && casillero.Tipo == TipoCasillero.PreguntaJuego;
    }

    private void AjustarPosicionAlTablero(Jugador jugador)
    {
        int ultimaPosicion = tablero.Cantidad - 1;

        if (jugador.PosicionActualId > ultimaPosicion)
        {
            jugador.EstablecerPosicion(ultimaPosicion);
        }
    }

    // ---------------------------------------------------------------- Vueltas

    private bool EstaEnLaMeta(Jugador jugador)
    {
        return jugador.PosicionActualId >= tablero.Cantidad - 1;
    }

    private EventoPartidaServidor ResolverLlegadaAMeta(Jugador jugador, int resultadoDado)
    {
        ResultadoVuelta resultado = gestorVueltas.ResolverLlegadaMeta(jugador);

        if (resultado == ResultadoVuelta.NecesitaPreguntas)
        {
            CambiarTurno();

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.TurnoCambiado,
                $"{jugador.Nombre} debe reunir más respuestas.",
                resultadoDado,
                ClientIdDelTurno);
        }

        if (resultado == ResultadoVuelta.Gano)
        {
            jugador.MarcarComoGanador();
            Fase = FasePartidaServidor.Terminada;

            return EventoPartidaServidor.Crear(
                TipoEventoPartida.Victoria,
                $"{jugador.Nombre} ganó la partida.",
                resultadoDado,
                ClientIdDelTurno);
        }

        CambiarTurno();

        return EventoPartidaServidor.Crear(
            TipoEventoPartida.TurnoCambiado,
            $"{jugador.Nombre} comenzó una nueva vuelta.",
            resultadoDado,
            ClientIdDelTurno);
    }

    // ------------------------------------------------------------ Intercambio

    public IReadOnlyList<ulong> ClientIds => clientIds;

    public int IndiceDe(ulong clientId)
    {
        int indice;
        return indiceJugadorPorClientId.TryGetValue(clientId, out indice) ? indice : -1;
    }

    /// <summary>El intercambio solo se puede usar en el turno propio, antes de tirar el dado.</summary>
    public bool PuedeIntercambiarAhora(int indiceJugador)
    {
        if (Fase != FasePartidaServidor.EsperandoDado) return false;
        if (indiceJugador != indiceJugadorActual) return false;
        return intercambio.PuedeUsar(jugadores[indiceJugador]);
    }

    public bool YaUsoIntercambio(int indiceJugador)
    {
        return intercambio.UsosRestantes(jugadores[indiceJugador]) <= 0;
    }

    public EventoPartidaServidor SolicitarIntercambio(ulong clientId, int indiceObjetivo)
    {
        if (Fase != FasePartidaServidor.EsperandoDado)
        {
            return EventoPartidaServidor.AccionInvalida(
                MensajesIntercambio.Describir(ResultadoIntercambio.NoEsMomento), ClientIdDelTurno);
        }

        if (clientId != ClientIdDelTurno)
        {
            return EventoPartidaServidor.AccionInvalida("No es tu turno.", ClientIdDelTurno);
        }

        if (indiceObjetivo < 0 || indiceObjetivo >= jugadores.Count)
        {
            return EventoPartidaServidor.AccionInvalida(
                MensajesIntercambio.Describir(ResultadoIntercambio.ObjetivoInvalido), ClientIdDelTurno);
        }

        Jugador solicitante = jugadores[indiceJugadorActual];
        Jugador objetivo = jugadores[indiceObjetivo];

        ResultadoIntercambio resultado = intercambio.Intercambiar(solicitante, objetivo);

        if (resultado != ResultadoIntercambio.Realizado)
        {
            return EventoPartidaServidor.AccionInvalida(
                MensajesIntercambio.Describir(resultado), ClientIdDelTurno);
        }

        registro.Info($"[PARTIDA SERVIDOR] Intercambio: {solicitante.Nombre} <-> {objetivo.Nombre}");

        return EventoPartidaServidor.Crear(
            TipoEventoPartida.IntercambioRealizado,
            MensajesIntercambio.Realizado(solicitante.Nombre, objetivo.Nombre),
            0,
            ClientIdDelTurno);
    }

    // -------------------------------------------------------------- Minijuego

    public EventoPartidaServidor FinalizarMinijuego(ulong clientIdGanador)
    {
        if (Fase != FasePartidaServidor.EsperandoMinijuego)
        {
            return EventoPartidaServidor.AccionInvalida(
                "No hay un minijuego pendiente.", ClientIdDelTurno);
        }

        if (!indiceJugadorPorClientId.TryGetValue(clientIdGanador, out int indiceGanador))
        {
            return EventoPartidaServidor.AccionInvalida(
                "El ganador no pertenece a esta partida.", ClientIdDelTurno);
        }

        Jugador ganador = jugadores[indiceGanador];
        ganador.SumarRespuestaPorMinijuego();

        CambiarTurno();

        return EventoPartidaServidor.Crear(
            TipoEventoPartida.TurnoCambiado,
            $"{ganador.Nombre} ganó el Pong y obtuvo una respuesta correcta.",
            0,
            ClientIdDelTurno);
    }

    // ------------------------------------------------------------------ Turnos

    private void CambiarTurno()
    {
        indiceJugadorActual = (indiceJugadorActual + 1) % jugadores.Count;
        Fase = FasePartidaServidor.EsperandoDado;

        if (eventos.AlCambiarTurno(indiceJugadorActual))
        {
            cambioEventoGlobalPendiente = true;
            registro.Info($"[PARTIDA SERVIDOR] Evento global: {eventos.Activo}");
        }

        registro.Info(
            $"[PARTIDA SERVIDOR] Turno cambiado. " +
            $"Ahora juega: {ClientIdDelTurno}. Fase: {Fase}");
    }
}
