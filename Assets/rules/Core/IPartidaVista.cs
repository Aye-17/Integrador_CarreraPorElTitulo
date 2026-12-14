using System;

/// <summary>
/// Contrato entre las reglas del juego y cualquier motor.
/// Rules solo conoce esta interfaz: el motor (Unity, Godot, etc.) la implementa.
/// Los metodos con Action avisan a Rules cuando la animacion/espera termino.
/// </summary>
public interface IPartidaVista
{
    void MostrarTurno(int indiceJugador);

    void LanzarDado(int indiceJugador, int resultado, Action alTerminar);
    void MoverFicha(int indiceJugador, int indiceCasillero, Action alTerminar);
    void Pausa(float segundos, Action alTerminar);

    /// <summary>Coloca la ficha de inmediato, sin animacion (lo usa el intercambio).</summary>
    void ColocarFicha(int indiceJugador, int indiceCasillero);

    // Devuelven false si la vista no pudo mostrarlo; Rules salta el turno para no trabarse.
    bool MostrarPreguntaRepetida(Jugador jugador);
    bool MostrarPregunta(Jugador jugador, TipoCasillero tipo);
    void MostrarResultado(Jugador jugador, bool esCorrecta);

    void MostrarIntentoBiblioteca(Jugador jugador, int resultadoDado);
    void MostrarCartelIrABiblioteca(Action alTerminar);

    void MostrarPenalizacion(Jugador jugador);
    void MostrarMovimientoEspecial(Jugador jugador, int movimiento);

    bool IniciarMinijuego(Jugador jugador);
    void MostrarVictoria(Jugador ganador);
}
