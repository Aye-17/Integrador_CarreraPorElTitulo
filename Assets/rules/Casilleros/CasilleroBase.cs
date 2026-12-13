using System.Collections.Generic;

/// <summary>
/// Base de todos los casilleros del tablero.
/// Cada tipo define su efecto sobre el jugador (o ninguno).
/// </summary>
public abstract class CasilleroBase
{
    public int Id { get; private set; }
    public TipoCasillero Tipo { get; protected set; }

    /// <summary>IDs de los casilleros a los que se puede ir desde aca.</summary>
    public List<int> SiguientesCasillerosIds { get; private set; }

    protected CasilleroBase(int id, List<int> siguientesIds)
    {
        Id = id;
        SiguientesCasillerosIds = siguientesIds ?? new List<int>();
    }

    public abstract void EjecutarEfecto(Jugador jugador);
}


