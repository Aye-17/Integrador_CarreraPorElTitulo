using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Capa de red de los eventos globales. Va en el mismo GameObject que NetworkLobbyServer.
/// Autoridad: el servidor. PartidaServidor (Rules) decide cuando empieza o termina un evento y
/// aplica su efecto al mover las fichas. Esta clase solo avisa a los clientes para que lo muestren.
///
/// RPC usados:
///  - EventoGlobalActualizadoClientRpc (servidor -> sala): evento activo (cartel e indicador)
///  - SolicitarEventoActualServerRpc   (cliente -> servidor): consulta al cargar la escena
/// </summary>
[RequireComponent(typeof(NetworkLobbyServer))]
public class EventosGlobalesRed : NetworkBehaviour
{
    public static EventosGlobalesRed Instance { get; private set; }

    /// <summary>Ultimo evento informado por el servidor.</summary>
    public TipoEventoGlobal ActivoActual { get; private set; } = TipoEventoGlobal.Ninguno;

    public event Action<TipoEventoGlobal> EventoActualizado;

    private NetworkLobbyServer lobby;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        lobby = GetComponent<NetworkLobbyServer>();
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        if (lobby == null) lobby = GetComponent<NetworkLobbyServer>();

        if (IsServer)
        {
            lobby.EstadoPartidaDifundido += AlDifundirseEstado;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && lobby != null)
        {
            lobby.EstadoPartidaDifundido -= AlDifundirseEstado;
        }
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    /// <summary>Se usa al empezar una partida para no mostrar datos de la anterior.</summary>
    public void ReiniciarLocal()
    {
        ActivoActual = TipoEventoGlobal.Ninguno;
    }

    // ============================================================ Servidor

    private void AlDifundirseEstado(Sala sala, PartidaServidor partida)
    {
        if (!partida.TomarCambioEventoGlobal()) return;

        EventoGlobalActualizadoClientRpc(
            (int)partida.EventoGlobalActivo,
            NetworkLobbyServer.CrearParametrosCliente(NetworkLobbyServer.ObtenerDestinatariosSala(sala)));
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarEventoActualServerRpc(ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!lobby.TryObtenerPartida(clientId, out Sala sala, out PartidaServidor partida)) return;

        EventoGlobalActualizadoClientRpc(
            (int)partida.EventoGlobalActivo,
            NetworkLobbyServer.CrearParametrosCliente(new ulong[] { clientId }));
    }

    // ============================================================ Clientes

    [ClientRpc]
    private void EventoGlobalActualizadoClientRpc(int tipoActivo, ClientRpcParams parametros = default)
    {
        ActivoActual = (TipoEventoGlobal)tipoActivo;
        EventoActualizado?.Invoke(ActivoActual);
    }
}
