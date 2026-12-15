using TMPro;
using UnityEngine;

/// <summary>
/// Pantalla de victoria: muestra el nombre del ganador.
/// Si la escena no tiene un texto asignado, crea uno por codigo.
/// </summary>
public class VictoriaManager : MonoBehaviour
{
    public static string NombreGanador;

    public TMP_Text textoGanador;

    private Canvas canvasPropio;

    private void Start()
    {
        string mensaje = string.IsNullOrEmpty(NombreGanador)
            ? "¡Fin de la partida!"
            : "¡" + NombreGanador + " ganó!";

        if (textoGanador == null)
        {
            textoGanador = CrearTextoPropio();
        }

        textoGanador.text = mensaje;
        textoGanador.gameObject.SetActive(true);
    }

    private void OnDestroy()
    {
        if (canvasPropio != null) Destroy(canvasPropio.gameObject);
    }

    private TMP_Text CrearTextoPropio()
    {
        canvasPropio = ConstructorUI.CrearCanvas("Canvas_Victoria", 100);

        TextMeshProUGUI texto = ConstructorUI.CrearTexto(canvasPropio.transform, "TextoGanador", "", 110);
        texto.enableWordWrapping = true;
        texto.fontStyle = FontStyles.Bold;
        texto.color = new Color(1f, 0.9f, 0.3f, 1f);
        ConstructorUI.Centrar(texto.rectTransform, new Vector2(1500, 200), new Vector2(0, 260));

        return texto;
    }
}
