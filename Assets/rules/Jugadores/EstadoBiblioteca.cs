using System;

/// <summary>
/// Reglas para salir de la biblioteca: sale con un 6 o al tercer intento.
/// </summary>
public class EstadoBiblioteca
{
    public bool EstaEnBiblioteca { get; private set; }
    public int Intentos { get; private set; }

    public void Ingresar()
    {
        EstaEnBiblioteca = true;
        Intentos = 0;
    }

    /// <returns>true si el jugador logro salir.</returns>
    public bool RegistrarIntento(int resultadoDado)
    {
        if (!EstaEnBiblioteca)
        {
            throw new InvalidOperationException("El jugador no está en la biblioteca.");
        }

        if (!ReglasJuego.DadoEsValido(resultadoDado))
        {
            throw new ArgumentOutOfRangeException(nameof(resultadoDado));
        }

        Intentos++;

        bool sale =
            resultadoDado == ReglasJuego.ResultadoQueLiberaDeBiblioteca ||
            Intentos >= ReglasJuego.MaximoIntentosBiblioteca;

        if (sale)
        {
            EstaEnBiblioteca = false;
        }

        return sale;
    }
}
