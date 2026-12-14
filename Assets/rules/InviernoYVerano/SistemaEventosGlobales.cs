/// <summary>
/// Eventos globales universitarios. Cada cierta cantidad de rondas completas se activa un
/// evento que dura una ronda y modifica cuanto avanza cada tirada de dado:
///   Verano  -> +1 casillero por tirada
///   Invierno -> -1 casillero por tirada (nunca menos de 1)
/// C# puro: lo comparten la partida local y la del servidor, asi las reglas son identicas.
/// </summary>
public class SistemaEventosGlobales
{
    private int rondasCompletadas;
    private TipoEventoGlobal proximoEvento = TipoEventoGlobal.Verano;

    public TipoEventoGlobal Activo { get; private set; } = TipoEventoGlobal.Ninguno;
    public int RondasCompletadas => rondasCompletadas;

    /// <summary>
    /// Se llama cada vez que cambia el turno, con el indice del jugador que pasa a jugar.
    /// Una ronda se completa cuando vuelve a jugar el primero. Devuelve true si cambio el evento activo.
    /// </summary>
    public bool AlCambiarTurno(int indiceJugadorNuevo)
    {
        if (indiceJugadorNuevo != 0) return false;

        rondasCompletadas++;

        if (Activo != TipoEventoGlobal.Ninguno)
        {
            Activo = TipoEventoGlobal.Ninguno;
            return true;
        }

        if (rondasCompletadas % ReglasJuego.RondasEntreEventos == 0)
        {
            Activo = proximoEvento;
            proximoEvento = proximoEvento == TipoEventoGlobal.Verano
                ? TipoEventoGlobal.Invierno
                : TipoEventoGlobal.Verano;
            return true;
        }

        return false;
    }

    public int ModificadorMovimiento
    {
        get
        {
            switch (Activo)
            {
                case TipoEventoGlobal.Verano: return ReglasJuego.ModificadorVerano;
                case TipoEventoGlobal.Invierno: return ReglasJuego.ModificadorInvierno;
                default: return 0;
            }
        }
    }

    /// <summary>Casilleros que realmente avanza una tirada con el evento activo.</summary>
    public int AjustarMovimiento(int casilleros)
    {
        int ajustado = casilleros + ModificadorMovimiento;
        return ajustado < 1 ? 1 : ajustado;
    }
}
