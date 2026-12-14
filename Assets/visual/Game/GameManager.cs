using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Punto de entrada en la escena. Solo conecta piezas:
/// referencias del Inspector, modo (local o red) y delegacion.
/// Las reglas viven en ControladorPartida (Rules).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instancia;

    [Header("Fichas de Jugadores (Asignar 4)")]
    public FichaVisual[] fichasVisuales3D;

    [Header("Script de la Cámara Principal")]
    public CamaraSigue camaraPrincipalScript;

    [Header("Dado 3D")]
    public DadoVisual dadoVisual;

    [Header("Configuración del Tablero")]
    public Transform contenedorCasillas;

    public TableroManager tableroManager;

    [Header("MINIJUEGO")]
    public MiniJuegoManager miniJuegoManager;

    private ConfiguracionPartida configuracion;
    private EscenaPartida escena;
    private ControladorPartida controlador;
    private SincronizadorVisualRed sincronizadorRed;

    private bool EsModoRed => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

    // API publica que usan otros scripts (UI, minijuego, red)
    public bool EsperandoRespuesta => controlador != null && controlador.EsperandoRespuesta;
    public bool JuegoTerminado => controlador != null && controlador.JuegoTerminado;
    public Jugador Ganador => controlador?.Ganador;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;

        ModoPartida modo = EsModoRed ? ModoPartida.Rapido : SesionPartida.ModoSeleccionado;
        configuracion = ConfiguracionPartida.Crear(modo);
    }

    private void Start()
    {
        if (contenedorCasillas == null)
        {
            Debug.LogError("[GameManager] No se asignó el Contenedor de Casillas.");
            return;
        }

        if (tableroManager == null) tableroManager = GetComponent<TableroManager>();
        if (miniJuegoManager == null) miniJuegoManager = FindObjectOfType<MiniJuegoManager>();

        escena = new EscenaPartida(contenedorCasillas, fichasVisuales3D, camaraPrincipalScript, dadoVisual);

        if (tableroManager != null)
        {
            tableroManager.InicializarTablero(escena.CantidadCasilleros);
        }

        if (EsModoRed)
        {
            // La red manda el estado; aca solo se refleja en pantalla.
            escena.ActivarFichas(0);
            sincronizadorRed = new SincronizadorVisualRed(escena, fichasVisuales3D.Length);

            if (IntercambioRed.Instance != null)
            {
                IntercambioRed.Instance.IntercambioRealizado += AlIntercambiarEnRed;
            }

            return;
        }

        IniciarPartidaLocal();
    }

    private void OnDestroy()
    {
        if (IntercambioRed.Instance != null)
        {
            IntercambioRed.Instance.IntercambioRealizado -= AlIntercambiarEnRed;
        }

        if (UIPreguntas.Instancia != null)
        {
            UIPreguntas.Instancia.RespuestaProcesada -= AlResponderPregunta;
        }
    }

    private void IniciarPartidaLocal()
    {
        int cantidad = Mathf.Min(
            SesionPartida.CantidadJugadores,
            fichasVisuales3D.Length,
            NombresJugadores.Todos.Length);

        escena.ActivarFichas(cantidad);

        Tablero tablero = tableroManager != null
            ? tableroManager.Modelo
            : new Tablero(null);

        var vista = new VistaPartidaUnity(escena, this, () => miniJuegoManager);

        controlador = new ControladorPartida(
            tablero,
            configuracion,
            vista,
            new GeneradorAleatorioUnity(),
            cantidad);

        if (UIPreguntas.Instancia != null)
        {
            UIPreguntas.Instancia.RespuestaProcesada += AlResponderPregunta;
        }

        for (int i = 0; i < cantidad; i++)
        {
            escena.ColocarFicha(i, 0);
        }

        controlador.Iniciar();
    }

    private void AlResponderPregunta(Jugador jugador, bool esCorrecta)
    {
        controlador?.ProcesarRespuestaPregunta(jugador, esCorrecta);
    }

    // ---------------------------------------------------------------- API

    public void TirarDado()
    {
        if (EsModoRed)
        {
            NetworkLobbyServer servidor = FindObjectOfType<NetworkLobbyServer>();
            if (servidor != null)
            {
                servidor.SolicitarTirarDadoServerRpc();
            }
            return;
        }

        controlador?.TirarDado();
    }

    public void ReanudarTurno()
    {
        controlador?.ReanudarTurno();
    }

    public void RegistrarGanadorMinijuego(Jugador ganador)
    {
        controlador?.RegistrarGanadorMinijuego(ganador);
    }

    public void SincronizarEstadoDesdeRed(int indiceJugadorTurno, int[] posicionesCasilleros, int valorDado)
    {
        sincronizadorRed?.Aplicar(indiceJugadorTurno, posicionesCasilleros, valorDado);
    }

    // ------------------------------------------------------------ Intercambio (local)

    public bool PuedeUsarIntercambio()
    {
        return controlador != null && controlador.PuedeUsarIntercambio();
    }

    public ResultadoIntercambio UsarIntercambio(int indiceObjetivo)
    {
        if (controlador == null) return ResultadoIntercambio.NoEsMomento;
        return controlador.UsarIntercambio(indiceObjetivo);
    }

    public int UsosDeIntercambioRestantes()
    {
        if (controlador == null) return 0;
        return controlador.UsosDeIntercambioRestantes(controlador.ObtenerJugadorActual());
    }

    private void AlIntercambiarEnRed(int indiceA, int indiceB, int casilleroA, int casilleroB, string mensaje)
    {
        if (sincronizadorRed != null)
        {
            sincronizadorRed.AplicarIntercambio(indiceA, indiceB, casilleroA, casilleroB);
        }
    }

    public TipoEventoGlobal EventoGlobalActivo()
    {
        return controlador != null ? controlador.EventoGlobalActivo : TipoEventoGlobal.Ninguno;
    }

    public Jugador ObtenerJugador(int indice)
    {
        return controlador?.ObtenerJugador(indice);
    }

    public Jugador ObtenerJugadorActual()
    {
        return controlador?.ObtenerJugadorActual();
    }

    public int ObtenerVueltasTotales()
    {
        return configuracion.VueltasTotales;
    }
}
