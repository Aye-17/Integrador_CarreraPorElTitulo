using System.Collections.Generic;

public class CasilleroBiblioteca : CasilleroBase
{
    public CasilleroBiblioteca(int id, List<int> siguientesIds)
        : base(id, siguientesIds)
    {
        Tipo = TipoCasillero.Biblioteca;
    }

    public override void EjecutarEfecto(Jugador jugador)
    {
        // Caer en la biblioteca es solo una visita.
        // Quien retiene a los jugadores es CasilleroEnviarBiblioteca.
    }
}
