using System;

/// <summary>Intercambio en partida local: consulta y ordena directamente al ControladorPartida.</summary>
public class FuenteIntercambioLocal : IFuenteIntercambio
{
    public event Action<string> Aviso;

    public EstadoIntercambio Consultar()
    {
        GameManager gm = GameManager.Instancia;
        if (gm == null) return EstadoIntercambio.Oculto;

        Jugador actual = gm.ObtenerJugadorActual();
        if (actual == null) return EstadoIntercambio.Oculto;

        EstadoIntercambio estado = new EstadoIntercambio
        {
            Visible = !gm.JuegoTerminado,
            Habilitado = gm.PuedeUsarIntercambio(),
            YaUsado = gm.UsosDeIntercambioRestantes() <= 0
        };

        for (int i = 0; ; i++)
        {
            Jugador otro = gm.ObtenerJugador(i);
            if (otro == null) break;
            if (otro.Id == actual.Id) continue;

            estado.Opciones.Add(new OpcionIntercambio
            {
                IndiceJugador = i,
                Nombre = otro.Nombre,
                Casillero = otro.PosicionActualId + 1
            });
        }

        return estado;
    }

    public void Solicitar(int indiceObjetivo)
    {
        GameManager gm = GameManager.Instancia;
        if (gm == null) return;

        Jugador actual = gm.ObtenerJugadorActual();
        Jugador objetivo = gm.ObtenerJugador(indiceObjetivo);

        ResultadoIntercambio resultado = gm.UsarIntercambio(indiceObjetivo);

        if (resultado == ResultadoIntercambio.Realizado && actual != null && objetivo != null)
        {
            Aviso?.Invoke(MensajesIntercambio.Realizado(actual.Nombre, objetivo.Nombre));
        }
        else
        {
            Aviso?.Invoke(MensajesIntercambio.Describir(resultado));
        }
    }
}
