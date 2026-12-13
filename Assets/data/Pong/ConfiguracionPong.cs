/// <summary>Valores ajustables del minijuego Pong.</summary>
public class ConfiguracionPong
{
    public int PuntosParaGanar { get; private set; }
    public float VelocidadPelota { get; private set; }
    public float VelocidadPaleta { get; private set; }

    public ConfiguracionPong(int puntosParaGanar, float velocidadPelota, float velocidadPaleta)
    {
        PuntosParaGanar = puntosParaGanar;
        VelocidadPelota = velocidadPelota;
        VelocidadPaleta = velocidadPaleta;
    }
}
