using System.Collections.Generic;

/// <summary>
/// Habilidad "Intercambio de posiciones": cada jugador puede, una vez por partida,
/// cambiar su casillero con el de otro jugador.
/// C# puro: no usa nada del motor. Lo comparten la partida local y la del servidor.
/// </summary>
public class SistemaIntercambio
{
    private readonly int cantidadCasilleros;
    private readonly Dictionary<int, int> usosPorJugador = new Dictionary<int, int>();

    public SistemaIntercambio(int cantidadCasilleros)
    {
        this.cantidadCasilleros = cantidadCasilleros;
    }

    public int UsosRestantes(Jugador jugador)
    {
        if (jugador == null) return 0;

        int usados;
        usosPorJugador.TryGetValue(jugador.Id, out usados);
        return ReglasJuego.UsosIntercambioPorJugador - usados;
    }

    /// <summary>El jugador conserva el uso y no esta bloqueado (biblioteca o meta).</summary>
    public bool PuedeUsar(Jugador jugador)
    {
        if (jugador == null) return false;
        if (UsosRestantes(jugador) <= 0) return false;
        if (jugador.EstaEnBiblioteca) return false;
        if (EstaEnMeta(jugador)) return false;
        return true;
    }

    public ResultadoIntercambio Intercambiar(Jugador solicitante, Jugador objetivo)
    {
        ResultadoIntercambio resultado = Evaluar(solicitante, objetivo);
        if (resultado != ResultadoIntercambio.Realizado) return resultado;

        int posicionSolicitante = solicitante.PosicionActualId;
        int posicionObjetivo = objetivo.PosicionActualId;

        solicitante.EstablecerPosicion(posicionObjetivo);
        objetivo.EstablecerPosicion(posicionSolicitante);

        int usados;
        usosPorJugador.TryGetValue(solicitante.Id, out usados);
        usosPorJugador[solicitante.Id] = usados + 1;

        return ResultadoIntercambio.Realizado;
    }

    private ResultadoIntercambio Evaluar(Jugador solicitante, Jugador objetivo)
    {
        if (solicitante == null || objetivo == null || solicitante.Id == objetivo.Id)
            return ResultadoIntercambio.ObjetivoInvalido;

        if (UsosRestantes(solicitante) <= 0)
            return ResultadoIntercambio.YaUtilizado;

        if (solicitante.EstaEnBiblioteca || objetivo.EstaEnBiblioteca)
            return ResultadoIntercambio.EnBiblioteca;

        if (EstaEnMeta(solicitante) || EstaEnMeta(objetivo))
            return ResultadoIntercambio.EnMeta;

        if (solicitante.PosicionActualId == objetivo.PosicionActualId)
            return ResultadoIntercambio.MismaPosicion;

        return ResultadoIntercambio.Realizado;
    }

    private bool EstaEnMeta(Jugador jugador)
    {
        return jugador.PosicionActualId >= cantidadCasilleros - 1;
    }
}
