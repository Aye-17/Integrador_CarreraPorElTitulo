using System.Collections.Generic;

/// <summary>
/// Arma los casilleros del tablero segun el diseño definido en Data (DisenoTablero).
/// </summary>
public static class TableroFactory
{
    public static List<CasilleroBase> CrearTablero(int cantidadCasilleros)
    {
        List<CasilleroBase> tablero = new List<CasilleroBase>();

        for (int i = 0; i < cantidadCasilleros; i++)
        {
            List<int> siguientesIds = i == cantidadCasilleros - 1
                ? new List<int>()
                : new List<int> { i + 1 };

            tablero.Add(CrearCasillero(i, siguientesIds));
        }

        return tablero;
    }

    public static CasilleroBase CrearCasillero(int id, List<int> siguientesIds)
    {
        if (DisenoTablero.Bibliotecas.Contains(id))
        {
            return new CasilleroBiblioteca(id, siguientesIds);
        }

        if (DisenoTablero.EnviarABiblioteca.TryGetValue(id, out int destinoBiblioteca))
        {
            return new CasilleroEnviarBiblioteca(id, siguientesIds, destinoBiblioteca);
        }

        if (DisenoTablero.Preguntas.Contains(id))
        {
            return new CasilleroPregunta(id, siguientesIds);
        }

        if (DisenoTablero.Juegos.Contains(id))
        {
            return new CasilleroJuego(id, siguientesIds);
        }

        if (DisenoTablero.Especiales.Contains(id))
        {
            return new CasilleroEspecial(id, siguientesIds);
        }

        return new CasilleroPreguntaJuego(id, siguientesIds);
    }
}
