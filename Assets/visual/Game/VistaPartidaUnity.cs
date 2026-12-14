using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Implementa IPartidaVista con Unity: animaciones, UI, minijuego y cambio de escena.
/// Traduce las ordenes de Rules a llamadas concretas del motor.
/// </summary>
public class VistaPartidaUnity : IPartidaVista
{
    private readonly EscenaPartida escena;
    private readonly MonoBehaviour corrutinas;
    private readonly Func<MiniJuegoManager> obtenerMiniJuego;

    public VistaPartidaUnity(
        EscenaPartida escena,
        MonoBehaviour corrutinas,
        Func<MiniJuegoManager> obtenerMiniJuego)
    {
        this.escena = escena;
        this.corrutinas = corrutinas;
        this.obtenerMiniJuego = obtenerMiniJuego;
    }

    public void MostrarTurno(int indiceJugador)
    {
        escena.EnfocarCamara(indiceJugador);

        if (UIJuego.Instancia != null)
        {
            UIJuego.Instancia.ActualizarInterfaz();
        }
    }

    public void LanzarDado(int indiceJugador, int resultado, Action alTerminar)
    {
        escena.LanzarDado(indiceJugador, resultado, alTerminar);
    }

    public void MoverFicha(int indiceJugador, int indiceCasillero, Action alTerminar)
    {
        escena.MoverFicha(indiceJugador, indiceCasillero, alTerminar);
    }

    public void ColocarFicha(int indiceJugador, int indiceCasillero)
    {
        escena.ColocarFicha(indiceJugador, indiceCasillero);
    }

    public void Pausa(float segundos, Action alTerminar)
    {
        corrutinas.StartCoroutine(EsperarYEjecutar(segundos, alTerminar));
    }

    private IEnumerator EsperarYEjecutar(float segundos, Action accion)
    {
        yield return new WaitForSeconds(segundos);
        accion?.Invoke();
    }

    public bool MostrarPreguntaRepetida(Jugador jugador)
    {
        if (UIPreguntas.Instancia == null) return false;

        return UIPreguntas.Instancia.MostrarPregunta(jugador);
    }

    public bool MostrarPregunta(Jugador jugador, TipoCasillero tipo)
    {
        if (UIPreguntas.Instancia == null) return false;

        return UIPreguntas.Instancia.MostrarPregunta(jugador, tipo);
    }

    public void MostrarResultado(Jugador jugador, bool esCorrecta)
    {
        if (UIJuego.Instancia != null)
        {
            UIJuego.Instancia.MostrarResultado(jugador, esCorrecta);
        }
    }

    public void MostrarIntentoBiblioteca(Jugador jugador, int resultadoDado)
    {
        if (UIJuego.Instancia != null)
        {
            UIJuego.Instancia.MostrarIntentoBiblioteca(jugador, resultadoDado);
        }
    }

    public void MostrarCartelIrABiblioteca(Action alTerminar)
    {
        if (UIJuego.Instancia == null)
        {
            alTerminar?.Invoke();
            return;
        }

        UIJuego.Instancia.MostrarCartelIrABiblioteca(() => alTerminar?.Invoke());
    }

    public void MostrarPenalizacion(Jugador jugador)
    {
        if (UIJuego.Instancia != null)
        {
            UIJuego.Instancia.MostrarPenalizacion(jugador);
        }
    }

    public void MostrarMovimientoEspecial(Jugador jugador, int movimiento)
    {
        if (UIJuego.Instancia != null)
        {
            UIJuego.Instancia.MostrarMovimientoEspecial(jugador, movimiento);
        }
    }

    public bool IniciarMinijuego(Jugador jugador)
    {
        MiniJuegoManager miniJuego = obtenerMiniJuego();
        if (miniJuego == null) return false;

        miniJuego.IniciarMinijuego(jugador);
        return true;
    }

    public void MostrarVictoria(Jugador ganador)
    {
        VictoriaManager.NombreGanador = ganador.Nombre;
        SceneManager.LoadScene(NombresEscenas.Victoria);
    }
}
