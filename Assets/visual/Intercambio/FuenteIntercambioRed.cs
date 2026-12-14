using System;
using Unity.Netcode;

/// <summary>
/// Intercambio en red: guarda lo que informa el servidor y envia el pedido por RPC.
/// No decide nada: el servidor valida.
/// </summary>
public class FuenteIntercambioRed : IFuenteIntercambio, IDisposable
{
    public event Action<string> Aviso;

    private ulong[] clientIds = new ulong[0];
    private bool[] puedeUsarAhora = new bool[0];
    private bool[] yaUsaron = new bool[0];
    private int[] posiciones = new int[0];

    private readonly NetworkLobbyServer lobby;
    private readonly IntercambioRed red;

    public FuenteIntercambioRed()
    {
        lobby = NetworkLobbyServer.Instance;
        red = IntercambioRed.Instance;

        if (lobby != null)
        {
            lobby.EstadoVisualActualizado += AlActualizarseEstadoVisual;
            lobby.ResultadoRecibido += AlRecibirResultado;
        }

        if (red != null)
        {
            red.DisponibilidadRecibida += AlRecibirDisponibilidad;
            red.IntercambioRealizado += AlRealizarseIntercambio;
            red.SolicitarDisponibilidadServerRpc();
        }
    }

    public void Dispose()
    {
        if (lobby != null)
        {
            lobby.EstadoVisualActualizado -= AlActualizarseEstadoVisual;
            lobby.ResultadoRecibido -= AlRecibirResultado;
        }

        if (red != null)
        {
            red.DisponibilidadRecibida -= AlRecibirDisponibilidad;
            red.IntercambioRealizado -= AlRealizarseIntercambio;
        }
    }

    public EstadoIntercambio Consultar()
    {
        int propio = IndicePropio();
        if (propio < 0) return EstadoIntercambio.Oculto;

        EstadoIntercambio estado = new EstadoIntercambio
        {
            Visible = true,
            Habilitado = propio < puedeUsarAhora.Length && puedeUsarAhora[propio],
            YaUsado = propio < yaUsaron.Length && yaUsaron[propio]
        };

        for (int i = 0; i < clientIds.Length; i++)
        {
            if (i == propio) continue;

            estado.Opciones.Add(new OpcionIntercambio
            {
                IndiceJugador = i,
                Nombre = "Jugador " + (i + 1),
                Casillero = (i < posiciones.Length ? posiciones[i] : 0) + 1
            });
        }

        return estado;
    }

    public void Solicitar(int indiceObjetivo)
    {
        if (red == null) return;
        red.SolicitarIntercambioServerRpc(indiceObjetivo);
    }

    private int IndicePropio()
    {
        if (NetworkManager.Singleton == null) return -1;

        ulong local = NetworkManager.Singleton.LocalClientId;
        for (int i = 0; i < clientIds.Length; i++)
        {
            if (clientIds[i] == local) return i;
        }
        return -1;
    }

    private void AlRecibirDisponibilidad(ulong[] ids, bool[] puedeAhora, bool[] usaron)
    {
        clientIds = ids;
        puedeUsarAhora = puedeAhora;
        yaUsaron = usaron;
    }

    private void AlActualizarseEstadoVisual(int indiceTurno, int[] nuevasPosiciones, int valorDado)
    {
        posiciones = nuevasPosiciones;
    }

    private void AlRealizarseIntercambio(int a, int b, int casilleroA, int casilleroB, string mensaje)
    {
        Aviso?.Invoke(mensaje);
    }

    private void AlRecibirResultado(string mensaje)
    {
        Aviso?.Invoke(mensaje);
    }
}
