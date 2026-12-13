/// <summary>
/// Salida de mensajes de diagnostico. Rules no sabe donde se escriben
/// (consola de Unity, archivo, etc.): eso lo decide el motor.
/// </summary>
public interface IRegistro
{
    void Info(string mensaje);
    void Error(string mensaje);
}
