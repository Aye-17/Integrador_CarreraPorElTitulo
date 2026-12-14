using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Capa de red del intercambio de posiciones. Va en el mismo GameObject que NetworkLobbyServer.
/// Autoridad: el servidor. El cliente solo pide ("quiero intercambiar con X"); el servidor
/// valida con PartidaServidor (Rules), modifica las posiciones y avisa a toda la sala.
///
/// RPC usados:
///  - SolicitarIntercambioServerRpc  (cliente -> servidor)
///  - SolicitarDisponibilidadServerRpc (cliente -> servidor)
///  - IntercambioRealizadoClientRpc  (servidor -> sala: efecto visual + aviso)
///  - DisponibilidadActualizadaClientRpc (servidor -> sala: quien puede usarlo ahora)
/// </summary>
[RequireComponent(typeof(NetworkLobbyServer))]
public class IntercambioRed : NetworkBehaviour
{
    public static IntercambioRed Instance { get; private set; }

    /// <summary>(clientIds en orden de jugador, puedeUsarAhora, yaUsaron)</summary>
    public event Action<ulong[], bool[], bool[]> DisponibilidadRecibida;

    /// <summary>(indiceSolicitante, indiceObjetivo, casilleroSolicitante, casilleroObjetivo, mensaje)</summary>
    public event Action<int, int, int, int, string> IntercambioRealizado;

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

    // ============================================================ Servidor

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarIntercambioServerRpc(int indiceObjetivo, ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!lobby.TryObtenerPartida(clientId, out Sala sala, out PartidaServidor partida)) return;

        int indiceSolicitante = partida.IndiceDe(clientId);
        EventoPartidaServidor evento = partida.SolicitarIntercambio(clientId, indiceObjetivo);

        if (!evento.EsValido)
        {
            lobby.EnviarResultadoACliente(clientId, evento.Mensaje);
            return;
        }

        IntercambioRealizadoClientRpc(
            indiceSolicitante,
            indiceObjetivo,
            partida.Jugadores[indiceSolicitante].PosicionActualId,
            partida.Jugadores[indiceObjetivo].PosicionActualId,
            new FixedString128Bytes(evento.Mensaje),
            NetworkLobbyServer.CrearParametrosCliente(NetworkLobbyServer.ObtenerDestinatariosSala(sala)));

        // Estado completo: mantiene sincronizadas posiciones y estadisticas en todos los clientes.
        lobby.EnviarEstadoPartidaASala(sala, partida, evento, clientId);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SolicitarDisponibilidadServerRpc(ServerRpcParams parametrosRpc = default)
    {
        ulong clientId = parametrosRpc.Receive.SenderClientId;

        if (!lobby.TryObtenerPartida(clientId, out Sala sala, out PartidaServidor partida)) return;

        EnviarDisponibilidad(partida, new ulong[] { clientId });
    }

    private void AlDifundirseEstado(Sala sala, PartidaServidor partida)
    {
        EnviarDisponibilidad(partida, NetworkLobbyServer.ObtenerDestinatariosSala(sala));
    }

    private void EnviarDisponibilidad(PartidaServidor partida, ulong[] destinatarios)
    {
        int cantidad = partida.Jugadores.Count;
        ulong[] ids = new ulong[cantidad];
        bool[] puedeUsarAhora = new bool[cantidad];
        bool[] yaUsaron = new bool[cantidad];

        for (int i = 0; i < cantidad; i++)
        {
            ids[i] = partida.ClientIds[i];
            puedeUsarAhora[i] = partida.PuedeIntercambiarAhora(i);
            yaUsaron[i] = partida.YaUsoIntercambio(i);
        }

        DisponibilidadActualizadaClientRpc(
            ids, puedeUsarAhora, yaUsaron,
            NetworkLobbyServer.CrearParametrosCliente(destinatarios));
    }

    // ============================================================ Clientes

    [ClientRpc]
    private void IntercambioRealizadoClientRpc(
        int indiceSolicitante,
        int indiceObjetivo,
        int casilleroSolicitante,
        int casilleroObjetivo,
        FixedString128Bytes mensaje,
        ClientRpcParams parametros = default)
    {
        IntercambioRealizado?.Invoke(
            indiceSolicitante, indiceObjetivo,
            casilleroSolicitante, casilleroObjetivo,
            mensaje.ToString());
    }

    [ClientRpc]
    private void DisponibilidadActualizadaClientRpc(
        ulong[] clientIds,
        bool[] puedeUsarAhora,
        bool[] yaUsaron,
        ClientRpcParams parametros = default)
    {
        DisponibilidadRecibida?.Invoke(clientIds, puedeUsarAhora, yaUsaron);
    }
}
