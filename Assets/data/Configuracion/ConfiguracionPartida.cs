
using System;

/// <summary>
/// Datos de cada modo de juego: cuantas vueltas hay y cuantas respuestas
/// correctas hacen falta en cada una.
/// </summary>
public class ConfiguracionPartida
{
    private static readonly int[] ObjetivosNormal = { 3, 4, 5 };
    private static readonly int[] ObjetivosRapido = { 1 };

    private readonly int[] objetivosPorVuelta;

    public ModoPartida Modo { get; private set; }
    public int VueltasTotales => objetivosPorVuelta.Length;

    private ConfiguracionPartida(ModoPartida modo, int[] objetivos)
    {
        Modo = modo;
        objetivosPorVuelta = objetivos;
    }

    public static ConfiguracionPartida Crear(ModoPartida modo)
    {
        int[] objetivos = modo == ModoPartida.Rapido
            ? ObjetivosRapido
            : ObjetivosNormal;

        return new ConfiguracionPartida(modo, objetivos);
    }

    public int ObtenerObjetivoDeVuelta(int vuelta)
    {
        int indice = Math.Min(Math.Max(vuelta - 1, 0), objetivosPorVuelta.Length - 1);
        return objetivosPorVuelta[indice];
    }

    public bool EsUltimaVuelta(int vuelta)
    {
        return vuelta >= VueltasTotales;
    }
}
