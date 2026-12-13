using System.Collections.Generic;

public class CasilleroEnviarBiblioteca : CasilleroBase
{
    public int DestinoBibliotecaId { get; private set; }

    public CasilleroEnviarBiblioteca(
        int id,
        List<int> siguientesIds,
        int destinoBibliotecaId)
        : base(id, siguientesIds)
    {
        Tipo = TipoCasillero.EnviarABiblioteca;
        DestinoBibliotecaId = destinoBibliotecaId;
    }

    public override void EjecutarEfecto(Jugador jugador)
    {
        jugador?.EnviarABiblioteca(DestinoBibliotecaId);
    }
}
