using TMPro;
using UnityEngine;

/// <summary>Pantalla de victoria: muestra el nombre del ganador.</summary>
public class VictoriaManager : MonoBehaviour
{
    public static string NombreGanador;

    public TMP_Text textoGanador;

    private void Start()
    {
        if (textoGanador != null)
        {
            textoGanador.text = "¡" + NombreGanador + " ganó!";
        }
    }
}
