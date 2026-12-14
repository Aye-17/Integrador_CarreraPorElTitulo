/// <summary>Evento global en red: lee lo que informo el servidor por RPC.</summary>
public class FuenteEventosRed : IFuenteEventos
{
    private readonly EventosGlobalesRed red;

    public FuenteEventosRed()
    {
        red = EventosGlobalesRed.Instance;

        if (red != null)
        {
            red.ReiniciarLocal();
            red.SolicitarEventoActualServerRpc();
        }
    }

    public TipoEventoGlobal Consultar()
    {
        return red != null ? red.ActivoActual : TipoEventoGlobal.Ninguno;
    }
}
