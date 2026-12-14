using System.Collections.Generic;

/// <summary>Lo que la interfaz necesita para dibujar el boton y la lista de rivales.</summary>
public class EstadoIntercambio
{
    public bool Visible;
    public bool Habilitado;
    public bool YaUsado;
    public List<OpcionIntercambio> Opciones = new List<OpcionIntercambio>();

    public static EstadoIntercambio Oculto => new EstadoIntercambio();
}
