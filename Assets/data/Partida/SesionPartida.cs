using System;

/// <summary>
/// Lo que el jugador elige en el menu antes de empezar la partida.
/// </summary>
public static class SesionPartida
{
    public static ModoPartida ModoSeleccionado { get; private set; } = ModoPartida.Normal;

    public static int CantidadJugadores { get; private set; } = ReglasJuego.MaximoJugadores;

    public static void SeleccionarModo(ModoPartida modo)
    {
        ModoSeleccionado = modo;
    }

    public static void SeleccionarCantidadJugadores(int cantidad)
    {
        CantidadJugadores = Math.Min(
            Math.Max(cantidad, ReglasJuego.MinimoJugadores),
            ReglasJuego.MaximoJugadores);
    }
}
