/// <summary>
/// Una pregunta tal como viene en los JSON.
/// Los nombres de los campos tienen que coincidir con las claves del archivo.
/// </summary>
[System.Serializable]
public class PreguntaData
{
    public string texto;
    public string[] opciones;
    public int indiceCorrecta;
}
