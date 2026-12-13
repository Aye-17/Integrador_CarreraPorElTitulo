using System;
using System.Collections.Generic;

/// <summary>
/// Casillero con un efecto al azar: avanzar, retroceder o perder el turno.
/// Guarda cual fue el ultimo efecto para que la vista pueda mostrarlo.
/// </summary>
public class CasilleroEspecial : CasilleroBase
{
    private enum TipoEfecto
    {
        Avanzar,
        Retroceder,
        Penalizacion
    }

    private static readonly Random azar = new Random();

    private static readonly TipoEfecto[] efectosDisponibles =
    {
        TipoEfecto.Avanzar,
        TipoEfecto.Retroceder,
        TipoEfecto.Penalizacion
    };

    public int UltimoMovimiento { get; private set; }
    public bool UltimoEfectoFuePenalizacion { get; private set; }

    public CasilleroEspecial(int id, List<int> siguientesIds)
        : base(id, siguientesIds)
    {
        Tipo = TipoCasillero.EfectoEspecial;
    }

    public override void EjecutarEfecto(Jugador jugador)
    {
        if (jugador == null) return;

        // Se reinicia el resultado anterior.
        UltimoMovimiento = 0;
        UltimoEfectoFuePenalizacion = false;

        TipoEfecto efecto = efectosDisponibles[azar.Next(efectosDisponibles.Length)];
        int cantidad = ReglasJuego.CasillerosMovimientoEspecial;

        switch (efecto)
        {
            case TipoEfecto.Avanzar:
                jugador.MoverInstantanio(cantidad);
                UltimoMovimiento = cantidad;
                break;

            case TipoEfecto.Retroceder:
                jugador.MoverInstantanio(-cantidad);
                UltimoMovimiento = -cantidad;
                break;

            case TipoEfecto.Penalizacion:
                jugador.AplicarPenalizacion();
                UltimoEfectoFuePenalizacion = true;
                break;
        }
    }
}

