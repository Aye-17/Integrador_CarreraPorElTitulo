/// <summary>Registro que no hace nada. Se usa cuando nadie pasa uno.</summary>
public class RegistroNulo : IRegistro
{
    public void Info(string mensaje) { }
    public void Error(string mensaje) { }
}
