using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Coordina el minijuego Pong. En modo local usa PartidaPong (Rules) para la
/// simulacion; en red solo muestra lo que envia el servidor y manda los controles.
/// La interfaz esta en MiniJuegoUI.
/// </summary>
public class MiniJuegoManager : MonoBehaviour
{
    public static MiniJuegoManager Instancia;

    // En modo local no hay clientes de red: se usan ids ficticios para PartidaPong.
    private const ulong IdRetadorLocal = 1;
    private const ulong IdRivalLocal = 2;

    private const float EsperaInicioLocal = 1f;
    private const float MaxDeltaTiempo = 0.05f;
    private const float IntervaloControlRed = 0.05f;

    [Header("Configuración del Pong")]
    public int puntosParaGanar = 3;
    public float velocidadPelota = 550f;
    public float velocidadPaleta = 650f;

    private MiniJuegoUI ui;

    // Modo local
    private PartidaPong pongLocal;
    private Jugador jugadorRetador;
    private Jugador jugadorRetado;
    private bool jugando;

    // Modo red
    private NetworkLobbyServer lobbyServidor;
    private bool modoRedPongActivo;
    private bool resultadoRedPong;
    private ulong clientIdRetadorRed;
    private ulong clientIdRivalRed;
    private ulong[] participantesPongRed;
    private float tiempoEnvioControlRed;

    // ------------------------------------------------------------ Ciclo de vida

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        ui = new MiniJuegoUI(ContinuarDespuesDelMinijuego);
    }

    private void Start()
    {
        lobbyServidor = NetworkLobbyServer.Instance != null
            ? NetworkLobbyServer.Instance
            : FindObjectOfType<NetworkLobbyServer>();

        if (lobbyServidor == null) return;

        lobbyServidor.SeleccionPongRecibida += MostrarSeleccionPongRed;
        lobbyServidor.PongPartidaIniciadaRecibida += IniciarPongRed;
        lobbyServidor.PongEstadoRecibido += AplicarEstadoPongRed;
        lobbyServidor.PongFinalizadoRecibido += MostrarResultadoPongRed;
    }

    private void OnDestroy()
    {
        if (lobbyServidor == null) return;

        lobbyServidor.SeleccionPongRecibida -= MostrarSeleccionPongRed;
        lobbyServidor.PongPartidaIniciadaRecibida -= IniciarPongRed;
        lobbyServidor.PongEstadoRecibido -= AplicarEstadoPongRed;
        lobbyServidor.PongFinalizadoRecibido -= MostrarResultadoPongRed;
    }

    private void Update()
    {
        if (modoRedPongActivo)
        {
            EnviarControlesRed();
            return;
        }

        if (jugando)
        {
            ActualizarPongLocal();
        }
    }

    // ================================================================= LOCAL

    public void IniciarMinijuego(Jugador jugador)
    {
        if (jugador == null) return;

        jugadorRetador = jugador;
        jugando = false;

        ui.MostrarSeleccion(jugador.Nombre + "\nELIGE A QUIÉN RETAR");
        CrearBotonesJugadores();
    }

    private void CrearBotonesJugadores()
    {
        ui.LimpiarBotonesRivales();

        int orden = 0;

        for (int i = 0; i < ReglasJuego.MaximoJugadores; i++)
        {
            Jugador rival = GameManager.Instancia.ObtenerJugador(i);

            if (rival == null || rival == jugadorRetador) continue;

            ui.AgregarBotonRival(orden, rival.Nombre, () => SeleccionarRival(rival));
            orden++;
        }
    }

    private void SeleccionarRival(Jugador rival)
    {
        if (rival == null) return;

        jugadorRetado = rival;

        pongLocal = new PartidaPong(
            IdRetadorLocal,
            new[] { IdRetadorLocal, IdRivalLocal },
            new ConfiguracionPong(puntosParaGanar, velocidadPelota, velocidadPaleta));

        pongLocal.IniciarConRival(IdRivalLocal);

        ui.MostrarPong(jugadorRetador.Nombre, jugadorRetado.Nombre);

        StartCoroutine(ComenzarPong());
    }

    private IEnumerator ComenzarPong()
    {
        jugando = false;

        yield return new WaitForSecondsRealtime(EsperaInicioLocal);

        jugando = true;
    }

    private void ActualizarPongLocal()
    {
        // Retador: W/S. Rival: flechas.
        pongLocal.AplicarControl(IdRetadorLocal, LeerEje(KeyCode.W, KeyCode.S));
        pongLocal.AplicarControl(IdRivalLocal, LeerEje(KeyCode.UpArrow, KeyCode.DownArrow));

        pongLocal.Simular(Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTiempo));

        MostrarEstado(pongLocal);

        if (pongLocal.Terminado)
        {
            FinalizarPongLocal();
        }
    }

    private void FinalizarPongLocal()
    {
        jugando = false;

        bool ganoRetador = pongLocal.ClientIdGanador == IdRetadorLocal;
        Jugador ganador = ganoRetador ? jugadorRetador : jugadorRetado;

        if (GameManager.Instancia != null)
        {
            GameManager.Instancia.RegistrarGanadorMinijuego(ganador);
        }

        ui.MostrarResultado(
            ganoRetador
                ? $"¡GANASTE!\n\n{ganador.Nombre}\n\n+1 RESPUESTA"
                : $"¡{ganador.Nombre} GANÓ!\n\n{ganador.Nombre}\n\n+1 RESPUESTA");

        if (UIJuego.Instancia != null)
        {
            UIJuego.Instancia.ActualizarInterfaz();
        }
    }

    // =================================================================== RED

    private void MostrarSeleccionPongRed(ulong clientIdRetador, ulong[] participantes)
    {
        modoRedPongActivo = false;
        jugando = false;
        resultadoRedPong = false;
        clientIdRetadorRed = clientIdRetador;
        participantesPongRed = participantes;

        bool soyRetador =
            NetworkManager.Singleton != null &&
            NetworkManager.Singleton.LocalClientId == clientIdRetador;

        if (soyRetador)
        {
            ui.MostrarSeleccion("ELIGE A QUIÉN RETAR\nTodos verán la partida");
            CrearBotonesRivalesPongRed();
        }
        else
        {
            ui.MostrarSeleccion(
                $"Jugador {ObtenerNumeroJugadorRed(clientIdRetador, participantes)} " +
                "está eligiendo rival.\nTodos verán el Pong.");
            ui.LimpiarBotonesRivales();
        }
    }

    private void CrearBotonesRivalesPongRed()
    {
        ui.LimpiarBotonesRivales();

        if (participantesPongRed == null) return;

        int orden = 0;

        for (int i = 0; i < participantesPongRed.Length; i++)
        {
            ulong clientIdRival = participantesPongRed[i];

            if (clientIdRival == clientIdRetadorRed) continue;

            Button boton = null;

            boton = ui.AgregarBotonRival(orden, $"Jugador {i + 1}", () =>
            {
                if (lobbyServidor == null)
                {
                    Debug.LogError("[MiniJuegoManager] No se encontró NetworkLobbyServer.");
                    return;
                }

                boton.interactable = false;
                ui.CambiarTitulo("Esperando que el servidor inicie el Pong...");
                lobbyServidor.SolicitarSeleccionarRivalPongServerRpc(clientIdRival);
            });

            orden++;
        }
    }

    private void IniciarPongRed(ulong clientIdRetador, ulong clientIdRival, ulong[] participantes)
    {
        modoRedPongActivo = true;
        resultadoRedPong = false;
        jugando = false;
        clientIdRetadorRed = clientIdRetador;
        clientIdRivalRed = clientIdRival;
        participantesPongRed = participantes;
        tiempoEnvioControlRed = 0f;

        ui.MostrarPong(
            $"Jugador {ObtenerNumeroJugadorRed(clientIdRetador, participantes)} (W/S)",
            $"Jugador {ObtenerNumeroJugadorRed(clientIdRival, participantes)} (↑/↓)");
    }

    private void AplicarEstadoPongRed(
        float posicionIzquierda,
        float posicionDerecha,
        float pelotaX,
        float pelotaY,
        int marcadorIzquierda,
        int marcadorDerecha)
    {
        if (!modoRedPongActivo) return;

        ui.ActualizarPong(
            posicionIzquierda,
            posicionDerecha,
            pelotaX,
            pelotaY,
            marcadorIzquierda,
            marcadorDerecha);
    }

    private void MostrarResultadoPongRed(ulong clientIdGanador, int marcadorIzquierda, int marcadorDerecha)
    {
        modoRedPongActivo = false;
        jugando = false;
        resultadoRedPong = true;

        int numeroGanador = ObtenerNumeroJugadorRed(clientIdGanador, participantesPongRed);

        ui.MostrarResultado(
            $"¡GANÓ EL JUGADOR {numeroGanador}!\n\n" +
            $"{marcadorIzquierda} - {marcadorDerecha}\n\n" +
            "+1 RESPUESTA CORRECTA");
    }

    private void EnviarControlesRed()
    {
        if (lobbyServidor == null || NetworkManager.Singleton == null) return;

        ulong clientIdLocal = NetworkManager.Singleton.LocalClientId;
        float movimiento;

        if (clientIdLocal == clientIdRetadorRed)
        {
            movimiento = LeerEje(KeyCode.W, KeyCode.S);
        }
        else if (clientIdLocal == clientIdRivalRed)
        {
            movimiento = LeerEje(KeyCode.UpArrow, KeyCode.DownArrow);
        }
        else
        {
            return; // Espectador: solo mira.
        }

        tiempoEnvioControlRed += Time.unscaledDeltaTime;
        if (tiempoEnvioControlRed < IntervaloControlRed) return;

        tiempoEnvioControlRed = 0f;
        lobbyServidor.SolicitarControlPongServerRpc(movimiento);
    }

    private static int ObtenerNumeroJugadorRed(ulong clientId, ulong[] participantes)
    {
        if (participantes != null)
        {
            for (int i = 0; i < participantes.Length; i++)
            {
                if (participantes[i] == clientId) return i + 1;
            }
        }

        return 0;
    }

    // ================================================================ COMUN

    private void MostrarEstado(PartidaPong pong)
    {
        ui.ActualizarPong(
            pong.PosicionIzquierda,
            pong.PosicionDerecha,
            pong.PelotaX,
            pong.PelotaY,
            pong.PuntosIzquierda,
            pong.PuntosDerecha);
    }

    private static float LeerEje(KeyCode arriba, KeyCode abajo)
    {
        return (Input.GetKey(arriba) ? 1f : 0f) - (Input.GetKey(abajo) ? 1f : 0f);
    }

    /// <summary>Lo llama el boton CONTINUAR de la pantalla de resultado.</summary>
    public void ContinuarDespuesDelMinijuego()
    {
        ui.Ocultar();

        if (resultadoRedPong)
        {
            resultadoRedPong = false;
            participantesPongRed = null;
            return;
        }

        jugadorRetador = null;
        jugadorRetado = null;

        if (GameManager.Instancia != null)
        {
            GameManager.Instancia.ReanudarTurno();
        }
    }
}
