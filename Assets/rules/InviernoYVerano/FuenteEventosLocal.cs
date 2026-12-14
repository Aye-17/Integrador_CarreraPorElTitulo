/// <summary>Evento global en partida local: lo lee del ControladorPartida via GameManager.</summary>
public class FuenteEventosLocal : IFuenteEventos
{
    public TipoEventoGlobal Consultar()
    {
        GameManager gm = GameManager.Instancia;
        return gm != null ? gm.EventoGlobalActivo() : TipoEventoGlobal.Ninguno;
    }
}
