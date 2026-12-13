/// <summary>Implementacion de Unity del azar que pide Rules.</summary>
public class GeneradorAleatorioUnity : IGeneradorAleatorio
{
    public int Entre(int minInclusivo, int maxExclusivo)
    {
        return UnityEngine.Random.Range(minInclusivo, maxExclusivo);
    }
}

