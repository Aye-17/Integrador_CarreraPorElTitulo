/// <summary>Textos de los eventos globales. Sin dependencias del motor.</summary>
public static class MensajesEventosGlobales
{
    public static string Titulo(TipoEventoGlobal tipo)
    {
        switch (tipo)
        {
            case TipoEventoGlobal.Verano: return "VERANO";
            case TipoEventoGlobal.Invierno: return "INVIERNO";
            default: return "";
        }
    }

    public static string Descripcion(TipoEventoGlobal tipo)
    {
        switch (tipo)
        {
            case TipoEventoGlobal.Verano:
                return "Llegan las materias de verano: durante esta ronda avanzas 1 casillero extra en cada tirada.";
            case TipoEventoGlobal.Invierno:
                return "El frio y las vacaciones te frenan: durante esta ronda avanzas 1 casillero menos en cada tirada (minimo 1).";
            default:
                return "";
        }
    }

    public static string Fin(TipoEventoGlobal tipo)
    {
        switch (tipo)
        {
            case TipoEventoGlobal.Verano: return "Termino el verano. El movimiento vuelve a ser normal.";
            case TipoEventoGlobal.Invierno: return "Termino el invierno. El movimiento vuelve a ser normal.";
            default: return "";
        }
    }

    public static string Indicador(TipoEventoGlobal tipo)
    {
        switch (tipo)
        {
            case TipoEventoGlobal.Verano: return "VERANO  (+1 por tirada)";
            case TipoEventoGlobal.Invierno: return "INVIERNO  (-1 por tirada)";
            default: return "";
        }
    }
}
