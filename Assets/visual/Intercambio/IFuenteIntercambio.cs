using System;

/// <summary>
/// De donde saca datos la interfaz del intercambio. Hay dos: partida local y red.
/// La UI no sabe cual esta usando.
/// </summary>
public interface IFuenteIntercambio
{
    event Action<string> Aviso;
    EstadoIntercambio Consultar();
    void Solicitar(int indiceObjetivo);
}
