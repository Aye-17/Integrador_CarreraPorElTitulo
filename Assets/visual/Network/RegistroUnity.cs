using UnityEngine;

/// <summary>Escribe el registro de Rules en la consola de Unity.</summary>
public class RegistroUnity : IRegistro
{
    public void Info(string mensaje)
    {
        Debug.Log(mensaje);
    }

    public void Error(string mensaje)
    {
        Debug.LogError(mensaje);
    }
}
