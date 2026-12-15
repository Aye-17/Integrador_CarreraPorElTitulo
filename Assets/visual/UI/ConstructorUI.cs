using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ayudas para armar interfaz uGUI por codigo (canvas, paneles, textos y botones).</summary>
/// <summary>Aspecto (sprite y fuente) copiado de un boton que ya existe en la escena.</summary>
public class EstiloUI
{
    private Sprite sprite;
    private Image.Type tipo;
    private TMP_FontAsset fuente;
    private Color colorTexto = Color.white;

    public bool TieneSprite => sprite != null;

    public static EstiloUI Desde(Button plantilla)
    {
        if (plantilla == null) return null;

        EstiloUI estilo = new EstiloUI();

        Image imagen = plantilla.GetComponent<Image>();
        if (imagen != null && imagen.sprite != null)
        {
            estilo.sprite = imagen.sprite;
            estilo.tipo = imagen.type == Image.Type.Simple ? Image.Type.Sliced : imagen.type;
        }

        TMP_Text texto = plantilla.GetComponentInChildren<TMP_Text>(true);
        if (texto != null)
        {
            estilo.fuente = texto.font;
            estilo.colorTexto = texto.color;
        }

        return estilo;
    }

    /// <summary>Pone el sprite de la plantilla. Devuelve true si habia uno.</summary>
    public bool AplicarFondo(Image destino)
    {
        if (sprite == null) return false;

        destino.sprite = sprite;
        destino.type = tipo;
        return true;
    }

    public void AplicarTexto(TMP_Text destino)
    {
        if (fuente != null) destino.font = fuente;
        destino.color = colorTexto;
    }

    public void AplicarABoton(GameObject boton)
    {
        Image imagen = boton.GetComponent<Image>();
        if (imagen != null && AplicarFondo(imagen)) imagen.color = Color.white;

        TMP_Text texto = boton.GetComponentInChildren<TMP_Text>(true);
        if (texto != null) AplicarTexto(texto);
    }
}

public static class ConstructorUI
{
    public static readonly Color ColorPanel = new Color(0.04f, 0.04f, 0.08f, 0.97f);
    public static readonly Color ColorBoton = new Color(0.25f, 0.25f, 0.7f, 1f);
    public static readonly Color ColorBotonDeshabilitado = new Color(0.3f, 0.3f, 0.34f, 0.9f);

    public static Canvas CrearCanvas(string nombre, int orden, Transform padre = null)
    {
        GameObject objeto = new GameObject(nombre);
        if (padre != null) objeto.transform.SetParent(padre, false);

        Canvas canvas = objeto.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;

        CanvasScaler escala = objeto.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        escala.matchWidthOrHeight = 0.5f;

        objeto.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void Centrar(RectTransform rect, Vector2 tamano, Vector2 posicion)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = tamano;
        rect.anchoredPosition = posicion;
    }

    public static GameObject CrearPanel(Transform padre, string nombre)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);
        objeto.AddComponent<Image>().color = ColorPanel;
        return objeto;
    }

    public static TextMeshProUGUI CrearTexto(Transform padre, string nombre, string texto, float tamano)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);

        TextMeshProUGUI tmp = objeto.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return tmp;
    }

    public static GameObject CrearBoton(Transform padre, string nombre, string texto)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);

        Image imagen = objeto.AddComponent<Image>();
        imagen.color = ColorBoton;

        Button boton = objeto.AddComponent<Button>();
        boton.targetGraphic = imagen;

        TextMeshProUGUI tmp = CrearTexto(objeto.transform, "Texto", texto, 28);
        Estirar(tmp.rectTransform);

        return objeto;
    }

    public static RectTransform CrearRectangulo(Transform padre, string nombre, Vector2 tamano)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);

        objeto.AddComponent<Image>().color = Color.white;

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.sizeDelta = tamano;
        return rect;
    }
}
