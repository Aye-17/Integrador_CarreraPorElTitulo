using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Componente de la escena que guarda el Tablero (Rules).
/// No tiene logica propia: se mantiene para no perder referencias del Inspector.
/// </summary>
public class TableroManager : MonoBehaviour
{
    public Tablero Modelo { get; private set; } = new Tablero(null);

    public List<CasilleroBase> ListaCasilleros => Modelo.Casilleros;

    public void InicializarTablero(int cantidadCasilleros)
    {
        Modelo = Tablero.Crear(cantidadCasilleros);
    }

    public CasilleroBase ObtenerCasillero(int idCasillero)
    {
        return Modelo.ObtenerCasillero(idCasillero);
    }

    public void EvaluarCasillero(int idCasillero, Jugador jugador)
    {
        Modelo.EvaluarCasillero(idCasillero, jugador);
    }
}
