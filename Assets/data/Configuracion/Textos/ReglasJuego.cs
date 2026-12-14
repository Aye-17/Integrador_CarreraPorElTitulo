/// <summary>
/// Valores fijos de las reglas. Un solo lugar para ajustarlos.
/// </summary>
public static class ReglasJuego
{
    public const int DadoMinimo = 1;
    public const int DadoMaximo = 6;

    public const int ResultadoQueLiberaDeBiblioteca = 6;
    public const int MaximoIntentosBiblioteca = 3;

    public const int CasillerosMovimientoEspecial = 2;

    /// <summary>Opcion que se envia cuando se acaba el tiempo de una pregunta (cuenta como incorrecta).</summary>
    public const int OpcionTiempoAgotado = -1;

    /// <summary>Veces que cada jugador puede usar el intercambio de posiciones por partida.</summary>
    public const int UsosIntercambioPorJugador = 1;

    /// <summary>Cada cuantas rondas completas se activa un evento global.</summary>
    public const int RondasEntreEventos = 1;
    public const int ModificadorVerano = 1;
    public const int ModificadorInvierno = -1;

    public const int MinimoJugadores = 2;
    public const int MaximoJugadores = 4;

    public static bool DadoEsValido(int resultado)
    {
        return resultado >= DadoMinimo && resultado <= DadoMaximo;
    }
}
