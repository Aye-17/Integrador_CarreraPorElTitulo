using System.Collections.Generic;

/// <summary>
/// El tablero: la lista de casilleros y como buscarlos.
/// C# puro; el motor solo lo muestra.
/// </summary>
public class Tablero
{
    private readonly List<CasilleroBase> casilleros;

    public List<CasilleroBase> Casilleros => casilleros;
    public int Cantidad => casilleros.Count;

    public Tablero(List<CasilleroBase> casilleros)
    {
        this.casilleros = casilleros ?? new List<CasilleroBase>();
    }

    public static Tablero Crear(int cantidadCasilleros)
    {
        return new Tablero(TableroFactory.CrearTablero(cantidadCasilleros));
    }

    public CasilleroBase ObtenerCasillero(int idCasillero)
    {
        for (int i = 0; i < casilleros.Count; i++)
        {
            if (casilleros[i].Id == idCasillero) return casilleros[i];
        }
        return null;
    }

    public void EvaluarCasillero(int idCasillero, Jugador jugador)
    {
        ObtenerCasillero(idCasillero)?.EjecutarEfecto(jugador);
    }
}
