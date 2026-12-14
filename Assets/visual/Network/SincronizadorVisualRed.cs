/// <summary>
/// Modo multijugador: la red manda el estado y esta clase solo lo refleja en pantalla.
/// No decide nada de las reglas.
/// </summary>
public class SincronizadorVisualRed
{
    private readonly EscenaPartida escena;
    private readonly int cantidadFichas;

    public SincronizadorVisualRed(EscenaPartida escena, int cantidadFichas)
    {
        this.escena = escena;
        this.cantidadFichas = cantidadFichas;
    }

    /// <summary>Teletransporta las dos fichas intercambiadas.</summary>
    public void AplicarIntercambio(int indiceA, int indiceB, int casilleroA, int casilleroB)
    {
        if (escena.CantidadCasilleros == 0) return;

        escena.ColocarFicha(indiceA, casilleroA);
        escena.ColocarFicha(indiceB, casilleroB);
    }

    public void Aplicar(int indiceJugadorTurno, int[] posicionesCasilleros, int valorDado)
    {
        if (escena.CantidadCasilleros == 0) return;

        // 1. Fichas segun cantidad real de jugadores en la sala
        for (int i = 0; i < cantidadFichas; i++)
        {
            if (i >= posicionesCasilleros.Length)
            {
                escena.ActivarFicha(i, false);
            }
            else if (!escena.FichaActiva(i))
            {
                escena.ActivarFicha(i, true);
                escena.ColocarFicha(i, posicionesCasilleros[i]);
            }
            else
            {
                escena.MoverFicha(i, posicionesCasilleros[i], null);
            }
        }

        // 2. Camara en la ficha del turno
        escena.EnfocarCamara(indiceJugadorTurno);

        // 3. Dado, si hubo tirada en este evento
        if (valorDado > 0)
        {
            escena.LanzarDado(indiceJugadorTurno, valorDado, null);
        }
    }
}
