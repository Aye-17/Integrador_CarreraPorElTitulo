/// <summary>
/// Abstrae el azar para que Rules no dependa de UnityEngine.Random.
/// Tambien permite testear el juego con tiradas fijas.
/// </summary>
public interface IGeneradorAleatorio
{
    /// <summary>Entero entre min (inclusivo) y max (exclusivo).</summary>
    int Entre(int minInclusivo, int maxExclusivo);
}
