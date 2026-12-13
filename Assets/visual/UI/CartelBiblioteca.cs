using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartel "Ir a la biblioteca": fondo oscuro, imagen y boton Aceptar.
/// Se arma por codigo sobre el Canvas de la escena.
/// </summary>
public class CartelBiblioteca
{
    private const float AltoBoton = 64f;
    private const float SeparacionBoton = 18f;

    private readonly GameObject panel;
    private Action alAceptar;

    public CartelBiblioteca(Canvas canvas, Texture2D textura, TMP_Text referenciaFuente)
    {
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        float anchoCanvas = canvasRect.rect.width;
        float altoCanvas = canvasRect.rect.height;

        if (anchoCanvas <= 0f || altoCanvas <= 0f)
        {
            anchoCanvas = Screen.width;
            altoCanvas = Screen.height;
        }

        // Tamaño de la imagen: 80% del ancho, sin pasar del 72% del alto.
        float aspecto = (float)textura.width / textura.height;
        float ancho = anchoCanvas * 0.8f;
        float alto = ancho / aspecto;

        if (alto > altoCanvas * 0.72f)
        {
            alto = altoCanvas * 0.72f;
            ancho = alto * aspecto;
        }

        panel = CrearFondo(canvas);
        CrearImagen(panel.transform, textura, ancho, alto);
        CrearBotonAceptar(panel.transform, alto, anchoCanvas, referenciaFuente);

        panel.SetActive(false);
    }

    public void Mostrar(Action alAceptar)
    {
        this.alAceptar = alAceptar;

        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
    }

    private void Aceptar()
    {
        panel.SetActive(false);

        Action callback = alAceptar;
        alAceptar = null;
        callback?.Invoke();
    }

    private static GameObject CrearFondo(Canvas canvas)
    {
        GameObject objeto = new GameObject("PanelCartelBiblioteca", typeof(RectTransform), typeof(Image));
        objeto.transform.SetParent(canvas.transform, false);

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        objeto.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        return objeto;
    }

    private static void CrearImagen(Transform padre, Texture2D textura, float ancho, float alto)
    {
        GameObject objeto = new GameObject("CartelIrABiblioteca", typeof(RectTransform), typeof(RawImage));
        objeto.transform.SetParent(padre, false);

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(ancho, alto);

        RawImage imagen = objeto.GetComponent<RawImage>();
        imagen.texture = textura;
        imagen.raycastTarget = false;
    }

    private void CrearBotonAceptar(Transform padre, float altoCartel, float anchoCanvas, TMP_Text referenciaFuente)
    {
        GameObject objetoBoton = new GameObject(
            "BotonAceptarBiblioteca", typeof(RectTransform), typeof(Image), typeof(Button));
        objetoBoton.transform.SetParent(padre, false);

        RectTransform rectBoton = objetoBoton.GetComponent<RectTransform>();
        rectBoton.anchorMin = new Vector2(0.5f, 0.5f);
        rectBoton.anchorMax = new Vector2(0.5f, 0.5f);
        rectBoton.anchoredPosition = new Vector2(0f, -(altoCartel * 0.5f) - SeparacionBoton - (AltoBoton * 0.5f));
        rectBoton.sizeDelta = new Vector2(Mathf.Min(anchoCanvas * 0.5f, 320f), AltoBoton);

        objetoBoton.GetComponent<Image>().color = new Color(0.12f, 0.38f, 0.22f, 1f);
        objetoBoton.GetComponent<Button>().onClick.AddListener(Aceptar);

        CrearTextoAceptar(objetoBoton.transform, referenciaFuente);
    }

    private static void CrearTextoAceptar(Transform padre, TMP_Text referenciaFuente)
    {
        GameObject objetoTexto = new GameObject("TextoAceptar", typeof(RectTransform), typeof(TextMeshProUGUI));
        objetoTexto.transform.SetParent(padre, false);

        RectTransform rect = objetoTexto.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(8f, 4f);
        rect.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI texto = objetoTexto.GetComponent<TextMeshProUGUI>();

        TMP_FontAsset fuente = referenciaFuente != null
            ? referenciaFuente.font
            : TMP_Settings.defaultFontAsset;

        if (fuente != null)
        {
            texto.font = fuente;
        }

        if (referenciaFuente != null)
        {
            texto.fontStyle = referenciaFuente.fontStyle;
            texto.fontSize = referenciaFuente.fontSize;
        }
        else
        {
            texto.fontSize = 28f;
        }

        texto.enableAutoSizing = true;
        texto.fontSizeMin = 18f;
        texto.fontSizeMax = 36f;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.text = "Aceptar";
    }
}
