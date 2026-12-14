using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Punto de contacto con la red (Netcode). Recibe los RPC, se los pasa a las
/// reglas (GestorSalas, PartidaServidor, PartidaPong) y reenvia el resultado
/// a los clientes. Las decisiones del juego viven en Rules.
/// </summary>
public class NetworkLobbyServer : NetworkBehaviour
{
    public static NetworkLobbyServer Instance { get; private set; }

    // ------------------------------------------------------------- Eventos

    // (textoPregunta, opciones, esPreguntaJuego)
    public event Action<string, string[], bool> PreguntaRecibida;
    public event Action<string, ulong> EstadoPartidaRecibido;
    public event Action<string> ResumenActualizado;
    public event Action<string> ResultadoRecibido;
    public event Action<int, int[], int> EstadoVisualActualizado;
    /// <summary>Solo en el servidor: se dispara despues de difundir el estado a una sala.</summary>
    public event Action<Sala, PartidaServidor> EstadoPartidaDifundido;
    public event Action<int[], int[]> EstadisticasJugadoresActualizadas;
    public event Action<ulong, ulong[]> SeleccionPongRecibida;
    public event Action<ulong, ulong, ulong[]> PongPartidaIniciadaRecibida;
    public event Action<float, float, float, float, int, int> PongEstadoRecibido;
    public event Action<ulong, int, int> PongFinalizadoRecibido;

    // -------------------------------------------------------------- Estado

    private readonly NetworkVariable<FixedString512Bytes> resumenSalas =
        new NetworkVariable<FixedString512Bytes>(
            new FixedString512Bytes(ResumenSalas.SinSalas),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    [Header("Configuración de Gameplay")]
    [SerializeField] private TextAsset archivoPreguntas;
    [SerializeField] private TextAsset archivoPreguntasJuegos;
    [SerializeField] private int cantidadCasilleros = 28;
    [SerializeField] private int puntosParaGanarPong = 5;
    [SerializeField] private float velocidadPelotaPong = 550f;
    [SerializeField] private float velocidadPaletaPong = 650f;

    private const float IntervaloActualizacionPong = 0.05f;

    private readonly IRegistro registro = new RegistroUnity();

    private GestorSalas gestorSalas;
    private BancoPreguntas bancoPreguntas;
    private BancoPreguntasJuegos bancoPreguntasJuegos;

    private readonly Dictionary<string, PartidaServidor> partidasPorSala =
        new Dictionary<string, PartidaServidor>();

    private readonly Dictionary<ulong, string> salaPorCliente =
        new Dictionary<ulong, string>();

    private readonly Dictionary<string, PartidaPong> pongPorSala =
        new Dictionary<string, PartidaPong>();

    public string ResumenActual => resumenSalas.Value.ToString();

    // ------------------------------------------------------------ Ciclo de vida

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        resumenSalas.OnValueChanged += AlCambiarResumenSalas;

        if (IsServer)
        {
            gestorSalas = new GestorSalas();
            CargarPreguntasDelServidor();
            ActualizarResumenEnServidor();
        }

        MostrarResumen(resumenSalas.Value.ToString());
    }

    public override void OnNetworkDespawn()
    {
        resumenSalas.OnValueChanged -= AlCambiarResumenSalas;
        pongPorSala.Clear();
    }

    private void Update()
    {
        if (!IsServer || pongPorSala.Count == 0) return;

        float deltaTiempo = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
        float deltaEnvio = Time.unscaledDeltaTime;
        List<string> partidasFinalizadas = new List<string>();

        foreach (KeyValuePair<string, PartidaPong> entrada in pongPorSala)
        {
            PartidaPong pong = entrada.Value;
            if (!pong.EnCurso) continue;

            pong.Simular(deltaTiempo);

            pong.TiempoDesdeEnvio += deltaEnvio;
            if (pong.TiempoDesdeEnvio >= IntervaloActualizacionPong)
            {
                pong.TiempoDesdeEnvio = 0f;
                EnviarEstadoPong(entrada.Key, pong);
            }

            if (pong.Terminado)
            {
                partidasFinalizadas.Add(entrada.Key);
            }
        }

        for (int i = 0; i < partidasFinalizadas.Count; i++)
        {
            FinalizarPongEnServidor(partidasFinalizadas[i]);
        }
    }

    private void CargarPreguntasDelServidor()
    {
        bancoPreguntas = CargadorPreguntas.CargarNormales(archivoPreguntas, nameof(NetworkLobbyServer));
        bancoPreguntasJuegos = CargadorPreguntas.CargarJuegos(archivoPreguntasJuegos, nameof(NetworkLobbyServer));
    }

    // ===================================================================
    // SALAS
    // ===================================================================

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarCrearSalaServerRpc(
        FixedString32Bytes nombreSala,
        int maxJugadores,
        ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (salaPorCliente.ContainsKey(clientId))
        {
            EnviarResultadoACliente(clientId, "Ya pertenecés a una sala.");
            return;
        }

        Sala nuevaSala = gestorSalas.CrearSala(clientId, nombreSala.ToString(), maxJugadores);

        if (nuevaSala == null)
        {
            EnviarResultadoACliente(clientId, "Configuración de sala inválida.");
            return;
        }

        salaPorCliente.Add(clientId, nuevaSala.Id);
        ActualizarResumenEnServidor();
        EnviarResultadoACliente(clientId, $"Sala creada: {nuevaSala.Id}");
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarUnirseSalaServerRpc(
        FixedString32Bytes idSala,
        ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (salaPorCliente.ContainsKey(clientId))
        {
            EnviarResultadoACliente(clientId, "Ya pertenecés a una sala.");
            return;
        }

        Sala sala = gestorSalas.ObtenerSala(idSala.ToString());

        if (sala == null)
        {
            EnviarResultadoACliente(clientId, "La sala indicada no existe.");
            return;
        }

        ResultadoUnionSala resultado = sala.IntentarUnir(clientId);

        if (resultado == ResultadoUnionSala.Jugador)
        {
            salaPorCliente.Add(clientId, sala.Id);
            ActualizarResumenEnServidor();
            EnviarResultadoACliente(clientId, $"Te uniste a {sala.Id} como jugador.");
            return;
        }

        if (resultado == ResultadoUnionSala.Espectador)
        {
            salaPorCliente.Add(clientId, sala.Id);
            ActualizarResumenEnServidor();
            EnviarResultadoACliente(clientId, $"Te uniste a {sala.Id} como espectador.");
            return;
        }

        if (resultado == ResultadoUnionSala.SalaLlena)
        {
            EnviarResultadoACliente(clientId, "La sala está llena.");
            return;
        }

        if (resultado == ResultadoUnionSala.SalaTerminada)
        {
            EnviarResultadoACliente(clientId, "La sala ya terminó.");
            return;
        }

        EnviarResultadoACliente(clientId, "Ya estabas dentro de esa sala.");
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarIniciarPartidaServerRpc(ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!salaPorCliente.TryGetValue(clientId, out string idSala))
        {
            EnviarResultadoACliente(clientId, "No pertenecés a ninguna sala.");
            return;
        }

        Sala sala = gestorSalas.ObtenerSala(idSala);

        if (sala == null)
        {
            EnviarResultadoACliente(clientId, "La sala no existe.");
            return;
        }

        if (bancoPreguntas == null || bancoPreguntas.preguntas == null || bancoPreguntas.preguntas.Length == 0)
        {
            EnviarResultadoACliente(clientId, "No hay preguntas configuradas en el servidor.");
            return;
        }

        PartidaServidor partida;

        try
        {
            // Si no hay preguntas de juegos cargadas, se usan las normales.
            bool hayPreguntasDeJuegos =
                bancoPreguntasJuegos != null &&
                bancoPreguntasJuegos.preguntasjuegos != null &&
                bancoPreguntasJuegos.preguntasjuegos.Length > 0;

            partida = new PartidaServidor(
                ConfiguracionPartida.Crear(ModoPartida.Rapido),
                sala.Jugadores,
                bancoPreguntas.preguntas,
                hayPreguntasDeJuegos ? bancoPreguntasJuegos.preguntasjuegos : bancoPreguntas.preguntas,
                cantidadCasilleros,
                registro
            );
        }
        catch (Exception excepcion)
        {
            EnviarResultadoACliente(clientId, $"No se pudo crear la partida: {excepcion.Message}");
            return;
        }

        if (!sala.IntentarIniciar(clientId))
        {
            EnviarResultadoACliente(clientId, "Solo el creador puede iniciar una sala con al menos dos jugadores.");
            return;
        }

        partidasPorSala.Add(sala.Id, partida);

        EnviarEstadoPartidaASala(
            sala,
            partida,
            EventoPartidaServidor.Crear(
                TipoEventoPartida.TurnoCambiado,
                "La partida comenzó.",
                0,
                partida.ClientIdDelTurno
            ),
            clientId
        );

        ActualizarResumenEnServidor();
        EnviarResultadoACliente(clientId, $"La partida de {sala.Id} comenzó.");

        CargarJuegoParaSala(sala);
    }

    private void CargarJuegoParaSala(Sala sala)
    {
        PrepararJuegoClientRpc(
            new FixedString32Bytes(sala.Id),
            CrearParametrosCliente(ObtenerDestinatariosSala(sala))
        );

        if (IsServer)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(NombresEscenas.JuegoRed, LoadSceneMode.Single);
        }
    }

    // ===================================================================
    // PARTIDA
    // ===================================================================

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarEstadoActualServerRpc(ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!salaPorCliente.TryGetValue(clientId, out string idSala)) return;

        Sala sala = gestorSalas.ObtenerSala(idSala);
        if (sala == null || sala.Estado != EstadoSala.EnJuego) return;

        if (!partidasPorSala.TryGetValue(idSala, out PartidaServidor partida)) return;

        EnviarEstadoPartidaASala(sala, partida, partida.ObtenerEstadoActual(), clientId);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarTirarDadoServerRpc(ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!salaPorCliente.TryGetValue(clientId, out string idSala))
        {
            EnviarResultadoACliente(clientId, "No pertenecés a una sala.");
            return;
        }

        Sala sala = gestorSalas.ObtenerSala(idSala);

        if (sala == null || sala.Estado != EstadoSala.EnJuego)
        {
            EnviarResultadoACliente(clientId, "La partida no está en curso.");
            return;
        }

        if (!partidasPorSala.TryGetValue(idSala, out PartidaServidor partida))
        {
            EnviarResultadoACliente(clientId, "No existe estado de partida.");
            return;
        }

        EventoPartidaServidor evento = partida.SolicitarTirarDado(clientId);

        if (!evento.EsValido)
        {
            EnviarResultadoACliente(clientId, evento.Mensaje);
            return;
        }

        EnviarEstadoPartidaASala(sala, partida, evento, clientId);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarResponderPreguntaServerRpc(
        int opcionSeleccionada,
        ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!salaPorCliente.TryGetValue(clientId, out string idSala))
        {
            EnviarResultadoACliente(clientId, "No pertenecés a una sala.");
            return;
        }

        if (!partidasPorSala.TryGetValue(idSala, out PartidaServidor partida))
        {
            EnviarResultadoACliente(clientId, "No existe una partida activa.");
            return;
        }

        Sala sala = gestorSalas.ObtenerSala(idSala);
        EventoPartidaServidor evento = partida.SolicitarRespuesta(clientId, opcionSeleccionada);

        if (!evento.EsValido)
        {
            EnviarResultadoACliente(clientId, evento.Mensaje);
            return;
        }

        EnviarEstadoPartidaASala(sala, partida, evento, clientId);
    }

    public void EnviarEstadoPartidaASala(
        Sala sala,
        PartidaServidor partida,
        EventoPartidaServidor evento,
        ulong clientIdEjecutor)
    {
        ClientRpcParams parametrosCliente = CrearParametrosCliente(ObtenerDestinatariosSala(sala));

        string estado = ConstruirEstadoPartida(partida, evento);
        // Durante el minijuego o con la partida terminada, nadie puede tirar el dado.
        ulong clientIdTurnoVisible =
            partida.Fase == FasePartidaServidor.EsperandoMinijuego ||
            partida.Fase == FasePartidaServidor.Terminada
                ? ulong.MaxValue
                : partida.ClientIdDelTurno;

        RecibirEstadoPartidaClientRpc(
            new FixedString512Bytes(estado.Length > 500 ? estado.Substring(0, 500) : estado),
            clientIdTurnoVisible,
            parametrosCliente
        );

        int cantidadJugadores = partida.Jugadores.Count;
        int[] posiciones = new int[cantidadJugadores];
        int[] vueltas = new int[cantidadJugadores];
        int[] correctas = new int[cantidadJugadores];
        int indiceTurno = 0;
        int indiceEjecutor = 0;

        for (int i = 0; i < cantidadJugadores; i++)
        {
            Jugador jugador = partida.Jugadores[i];
            posiciones[i] = jugador.PosicionActualId;
            vueltas[i] = jugador.RondaActual;
            correctas[i] = jugador.RespuestasCorrectas;

            if (i < sala.Jugadores.Count)
            {
                if (sala.Jugadores[i] == partida.ClientIdDelTurno)
                    indiceTurno = i;

                if (sala.Jugadores[i] == clientIdEjecutor)
                    indiceEjecutor = i;
            }
        }

        int indiceVisual = evento.ResultadoDado > 0 ? indiceEjecutor : indiceTurno;

        RecibirEstadoVisualClientRpc(indiceVisual, posiciones, evento.ResultadoDado, parametrosCliente);
        RecibirEstadisticasJugadoresClientRpc(vueltas, correctas, parametrosCliente);

        if (evento.Tipo == TipoEventoPartida.PreguntaPendiente && evento.Pregunta != null)
        {
            EnviarPreguntaACliente(partida.ClientIdDelTurno, evento.Pregunta, evento.EsPreguntaJuego);
        }

        if (evento.Tipo == TipoEventoPartida.MinijuegoPendiente)
        {
            IniciarSeleccionPong(sala, partida);
        }

        if (evento.Tipo == TipoEventoPartida.Victoria)
        {
            FinalizarPartidaEnRed(sala, partida);
        }

        EstadoPartidaDifundido?.Invoke(sala, partida);
    }

    /// <summary>Busca la sala y la partida en curso de un cliente (solo servidor).</summary>
    public bool TryObtenerPartida(ulong clientId, out Sala sala, out PartidaServidor partida)
    {
        sala = null;
        partida = null;

        if (!salaPorCliente.TryGetValue(clientId, out string idSala)) return false;
        if (!partidasPorSala.TryGetValue(idSala, out partida)) return false;

        sala = gestorSalas.ObtenerSala(idSala);
        return sala != null;
    }

    // ===================================================================
    // VICTORIA
    // ===================================================================

    /// <summary>Segundos que se ve el ultimo movimiento antes de pasar a la pantalla de victoria.</summary>
    private const float EsperaAntesDeVictoria = 3f;

    private void FinalizarPartidaEnRed(Sala sala, PartidaServidor partida)
    {
        // Solo la primera vez: ObtenerEstadoActual tambien devuelve "Victoria".
        if (!IsServer || sala.Estado != EstadoSala.EnJuego) return;

        string nombreGanador = "Jugador";

        for (int i = 0; i < partida.Jugadores.Count; i++)
        {
            if (partida.Jugadores[i].Gano)
            {
                nombreGanador = partida.Jugadores[i].Nombre;
            }
        }

        sala.Terminar();
        ActualizarResumenEnServidor();

        MostrarVictoriaClientRpc(
            new FixedString64Bytes(nombreGanador),
            CrearParametrosCliente(ObtenerDestinatariosSala(sala))
        );

        StartCoroutine(CargarVictoriaTrasEspera());
    }

    private IEnumerator CargarVictoriaTrasEspera()
    {
        yield return new WaitForSeconds(EsperaAntesDeVictoria);

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(NombresEscenas.VictoriaRed, LoadSceneMode.Single);
        }
    }

    [ClientRpc]
    private void MostrarVictoriaClientRpc(
        FixedString64Bytes nombreGanador,
        ClientRpcParams parametrosRpc = default)
    {
        // VictoriaManager lee este nombre al cargarse la escena.
        VictoriaManager.NombreGanador = nombreGanador.ToString();
    }

    private static string ConstruirEstadoPartida(PartidaServidor partida, EventoPartidaServidor evento)
    {
        StringBuilder estado = new StringBuilder();
        estado.AppendLine(evento.Mensaje);
        estado.AppendLine($"Turno: Cliente {partida.ClientIdDelTurno}");
        return estado.ToString();
    }

    private void EnviarPreguntaACliente(ulong clientId, PreguntaVisible pregunta, bool esPreguntaJuego)
    {
        if (pregunta == null) return;

        RecibirPreguntaClientRpc(
            new FixedString128Bytes(pregunta.Texto ?? "¿Pregunta?"),
            new FixedString128Bytes(ObtenerOpcion(pregunta, 0, "Opción A")),
            new FixedString128Bytes(ObtenerOpcion(pregunta, 1, "Opción B")),
            new FixedString128Bytes(ObtenerOpcion(pregunta, 2, "Opción C")),
            new FixedString128Bytes(ObtenerOpcion(pregunta, 3, "Opción D")),
            esPreguntaJuego,
            CrearParametrosCliente(new ulong[] { clientId })
        );
    }

    private static string ObtenerOpcion(PreguntaVisible pregunta, int indice, string porDefecto)
    {
        return pregunta.Opciones != null && pregunta.Opciones.Length > indice
            ? pregunta.Opciones[indice]
            : porDefecto;
    }

    // ===================================================================
    // PONG
    // ===================================================================

    private void IniciarSeleccionPong(Sala sala, PartidaServidor partida)
    {
        if (!IsServer || pongPorSala.ContainsKey(sala.Id)) return;

        PartidaPong pong = new PartidaPong(
            partida.ClientIdDelTurno,
            sala.Jugadores.ToArray(),
            new ConfiguracionPong(puntosParaGanarPong, velocidadPelotaPong, velocidadPaletaPong)
        );

        if (!pong.Participantes.Contains(pong.ClientIdRetador))
        {
            Debug.LogError("[PONG RED] El jugador del turno no pertenece a la sala.");
            return;
        }

        pongPorSala.Add(sala.Id, pong);

        RecibirSeleccionPongClientRpc(
            pong.ClientIdRetador,
            pong.Participantes,
            CrearParametrosCliente(ObtenerDestinatariosSala(sala))
        );
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarSeleccionarRivalPongServerRpc(
        ulong clientIdRival,
        ServerRpcParams parametrosRpc = default)
    {
        ulong clientIdRetador = parametrosRpc.Receive.SenderClientId;

        if (!salaPorCliente.TryGetValue(clientIdRetador, out string idSala) ||
            !pongPorSala.TryGetValue(idSala, out PartidaPong pong))
        {
            EnviarResultadoACliente(clientIdRetador, "No hay una selección de Pong pendiente.");
            return;
        }

        Sala sala = gestorSalas.ObtenerSala(idSala);
        if (sala == null ||
            !pong.PuedeElegirRival(clientIdRetador, clientIdRival) ||
            NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.ConnectedClients.ContainsKey(clientIdRival))
        {
            EnviarResultadoACliente(clientIdRetador, "No se puede elegir ese rival para el Pong.");
            return;
        }

        if (!partidasPorSala.ContainsKey(idSala))
        {
            EnviarResultadoACliente(clientIdRetador, "No se encontró la partida de la sala.");
            return;
        }

        pong.IniciarConRival(clientIdRival);

        RecibirPongPartidaIniciadaClientRpc(
            pong.ClientIdRetador,
            pong.ClientIdRival,
            pong.Participantes,
            CrearParametrosCliente(ObtenerDestinatariosSala(sala))
        );

        EnviarEstadoPong(idSala, pong);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarControlPongServerRpc(
        float movimiento,
        ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!salaPorCliente.TryGetValue(clientId, out string idSala) ||
            !pongPorSala.TryGetValue(idSala, out PartidaPong pong) ||
            !pong.EnCurso)
        {
            Debug.LogWarning($"[PONG RED] Se rechazó el control del cliente {clientId}: no hay una partida activa.");
            return;
        }

        switch (pong.AplicarControl(clientId, movimiento))
        {
            case ResultadoControlPong.MovimientoInvalido:
                Debug.LogWarning($"[PONG RED] Se rechazó un movimiento inválido del cliente {clientId}.");
                break;

            case ResultadoControlPong.NoParticipa:
                Debug.LogWarning($"[PONG RED] El cliente {clientId} no participa en esta partida.");
                break;
        }
    }

    private void EnviarEstadoPong(string idSala, PartidaPong pong)
    {
        Sala sala = gestorSalas.ObtenerSala(idSala);
        if (sala == null) return;

        RecibirEstadoPongClientRpc(
            pong.PosicionIzquierda,
            pong.PosicionDerecha,
            pong.PelotaX,
            pong.PelotaY,
            pong.PuntosIzquierda,
            pong.PuntosDerecha,
            CrearParametrosCliente(ObtenerDestinatariosSala(sala))
        );
    }

    private void FinalizarPongEnServidor(string idSala)
    {
        if (!pongPorSala.TryGetValue(idSala, out PartidaPong pong)) return;

        if (!partidasPorSala.TryGetValue(idSala, out PartidaServidor partida))
        {
            Debug.LogError($"[PONG RED] No se encontró la partida de {idSala} al finalizar.");
            pongPorSala.Remove(idSala);
            return;
        }

        Sala sala = gestorSalas.ObtenerSala(idSala);
        if (sala == null)
        {
            Debug.LogError($"[PONG RED] No se encontró la sala {idSala} al finalizar.");
            pongPorSala.Remove(idSala);
            return;
        }

        EventoPartidaServidor evento = partida.FinalizarMinijuego(pong.ClientIdGanador);
        if (!evento.EsValido)
        {
            Debug.LogError($"[PONG RED] No se pudo finalizar el minijuego: {evento.Mensaje}");
            pongPorSala.Remove(idSala);
            return;
        }

        RecibirPongFinalizadoClientRpc(
            pong.ClientIdGanador,
            pong.PuntosIzquierda,
            pong.PuntosDerecha,
            CrearParametrosCliente(ObtenerDestinatariosSala(sala))
        );

        pongPorSala.Remove(idSala);
        EnviarEstadoPartidaASala(sala, partida, evento, pong.ClientIdGanador);
    }

    // ===================================================================
    // ENVIO A CLIENTES
    // ===================================================================

    private void ActualizarResumenEnServidor()
    {
        if (!IsServer) return;

        resumenSalas.Value = new FixedString512Bytes(ResumenSalas.Construir(gestorSalas));
    }

    public void EnviarResultadoACliente(ulong clientId, string mensaje)
    {
        RecibirResultadoClientRpc(
            new FixedString128Bytes(mensaje ?? ""),
            CrearParametrosCliente(new ulong[] { clientId })
        );
    }

    public static ulong[] ObtenerDestinatariosSala(Sala sala)
    {
        List<ulong> destinatarios = new List<ulong>();
        destinatarios.AddRange(sala.Jugadores);
        destinatarios.AddRange(sala.Espectadores);
        return destinatarios.ToArray();
    }

    public static ClientRpcParams CrearParametrosCliente(ulong[] destinatarios)
    {
        return new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = destinatarios
            }
        };
    }

    // ===================================================================
    // CLIENT RPC (llegan a los clientes y se reenvian como eventos)
    // ===================================================================

    [ClientRpc]
    private void PrepararJuegoClientRpc(
        FixedString32Bytes idSala,
        ClientRpcParams parametrosRpc = default)
    {
        SesionRedCliente.EstablecerSala(idSala.ToString());
    }

    [ClientRpc]
    private void RecibirSeleccionPongClientRpc(
        ulong clientIdRetador,
        ulong[] participantes,
        ClientRpcParams parametrosRpc = default)
    {
        SeleccionPongRecibida?.Invoke(clientIdRetador, participantes);
    }

    [ClientRpc]
    private void RecibirPongPartidaIniciadaClientRpc(
        ulong clientIdRetador,
        ulong clientIdRival,
        ulong[] participantes,
        ClientRpcParams parametrosRpc = default)
    {
        PongPartidaIniciadaRecibida?.Invoke(clientIdRetador, clientIdRival, participantes);
    }

    [ClientRpc]
    private void RecibirEstadoPongClientRpc(
        float posicionIzquierda,
        float posicionDerecha,
        float pelotaX,
        float pelotaY,
        int puntosIzquierda,
        int puntosDerecha,
        ClientRpcParams parametrosRpc = default)
    {
        PongEstadoRecibido?.Invoke(
            posicionIzquierda,
            posicionDerecha,
            pelotaX,
            pelotaY,
            puntosIzquierda,
            puntosDerecha
        );
    }

    [ClientRpc]
    private void RecibirPongFinalizadoClientRpc(
        ulong clientIdGanador,
        int puntosIzquierda,
        int puntosDerecha,
        ClientRpcParams parametrosRpc = default)
    {
        PongFinalizadoRecibido?.Invoke(clientIdGanador, puntosIzquierda, puntosDerecha);
    }

    [ClientRpc]
    private void RecibirEstadoVisualClientRpc(
        int indiceJugadorTurno,
        int[] posicionesCasilleros,
        int valorDado,
        ClientRpcParams parametrosRpc = default)
    {
        EstadoVisualActualizado?.Invoke(indiceJugadorTurno, posicionesCasilleros, valorDado);
    }

    [ClientRpc]
    private void RecibirEstadisticasJugadoresClientRpc(
        int[] vueltasPorJugador,
        int[] correctasPorJugador,
        ClientRpcParams parametrosRpc = default)
    {
        EstadisticasJugadoresActualizadas?.Invoke(vueltasPorJugador, correctasPorJugador);
    }

    [ClientRpc]
    private void RecibirEstadoPartidaClientRpc(
        FixedString512Bytes estado,
        ulong clientIdDelTurno,
        ClientRpcParams parametrosRpc = default)
    {
        EstadoPartidaRecibido?.Invoke(estado.ToString(), clientIdDelTurno);
    }

    [ClientRpc]
    private void RecibirPreguntaClientRpc(
        FixedString128Bytes texto,
        FixedString128Bytes opcion0,
        FixedString128Bytes opcion1,
        FixedString128Bytes opcion2,
        FixedString128Bytes opcion3,
        bool esPreguntaJuego,
        ClientRpcParams parametrosRpc = default)
    {
        PreguntaRecibida?.Invoke(
            texto.ToString(),
            new string[]
            {
                opcion0.ToString(),
                opcion1.ToString(),
                opcion2.ToString(),
                opcion3.ToString()
            },
            esPreguntaJuego
        );
    }

    [ClientRpc]
    private void RecibirResultadoClientRpc(
        FixedString128Bytes mensaje,
        ClientRpcParams parametrosRpc = default)
    {
        ResultadoRecibido?.Invoke(mensaje.ToString());
    }

    private void AlCambiarResumenSalas(FixedString512Bytes anterior, FixedString512Bytes actual)
    {
        MostrarResumen(actual.ToString());
    }

    private void MostrarResumen(string resumen)
    {
        ResumenActualizado?.Invoke(resumen);
    }
}
