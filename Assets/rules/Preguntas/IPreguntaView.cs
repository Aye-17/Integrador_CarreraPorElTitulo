using System;

/// <summary>
/// Lo que el presenter necesita de la pantalla de preguntas.
/// La implementa la UI del motor.
/// </summary>
public interface IPreguntaView
{
    event Action<int> OpcionSeleccionada;

    void MostrarPreguntaEnPantalla(PreguntaData pregunta);
    void OcultarPregunta();
}
