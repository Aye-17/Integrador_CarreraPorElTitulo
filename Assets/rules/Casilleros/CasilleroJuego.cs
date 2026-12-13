using System.Collections.Generic;

public class CasilleroJuego : CasilleroBase
{
    public CasilleroJuego(int id, List<int> siguientesIds)
        : base(id, siguientesIds)
    {
        Tipo = TipoCasillero.Juego;
    }

    public override void EjecutarEfecto(Jugador jugador)
    {
        // Sin efecto directo: el ControladorPartida pide iniciar el minijuego a la vista.
    }
}
