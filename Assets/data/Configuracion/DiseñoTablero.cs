
using System.Collections.Generic;

/// <summary>
/// Que tipo de casillero va en cada posicion del tablero.
/// Los ids que no figuran aca usan el casillero por defecto (ver TableroFactory).
/// </summary>
public static class DisenoTablero
{
    public static readonly HashSet<int> Preguntas =
        new HashSet<int> { 2, 5, 7, 9, 12, 14, 16, 19, 21, 23, 26 };

    public static readonly HashSet<int> Juegos =
        new HashSet<int> { 3, 17 };

    public static readonly HashSet<int> Especiales =
        new HashSet<int> { 10, 24 };

    public static readonly HashSet<int> Bibliotecas =
        new HashSet<int> { 4, 18 };

    /// <summary>Casillero que envia a la biblioteca -> casillero de destino.</summary>
    public static readonly Dictionary<int, int> EnviarABiblioteca =
        new Dictionary<int, int>
        {
            { 11, 18 },
            { 25, 4 }
        };
}
