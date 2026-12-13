using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz del minijuego Pong, armada por codigo: seleccion de rival, cancha
/// y resultado. No tiene reglas; solo muestra lo que le indica MiniJuegoManager.
/// </summary>
public class MiniJuegoUI
{
    private const string PrefijoBotonRival = "BotonRival";
    private const float PaletaX = PartidaPong.PosicionXPaleta;

    private static readonly Color ColorPanel = new Color(0.04f, 0.04f, 0.08f, 0.97f);
    private static readonly Color ColorBoton = new Color(0.25f, 0.25f, 0.7f, 1f);

    private Canvas canvas;

    private GameObject panelPrincipal;
    private GameObject panelSeleccion;
    private GameObject panelPong;
    private GameObject panelResultado;

    private TextMeshProUGUI titulo;
    private TextMeshProUGUI jugadorIzquierda;
    private TextMeshProUGUI jugadorDerecha;
    private TextMeshProUGUI marcador;
    private TextMeshProUGUI resultado;

    private RectTransform paletaIzquierda;
    private RectTransform paletaDerecha;
    private RectTransform pelota;

    public MiniJuegoUI(Action alContinuar)
    {
        CrearCanvas();
        CrearInterfaz(alContinuar);
        Ocultar();
    }

    // ================================================================ API

    public void Ocultar()
    {
        panelPrincipal.SetActive(false);
    }

    public void MostrarSeleccion(string texto)
    {
        MostrarPaneles(seleccion: true, pong: false, resultadoFinal: false);
        titulo.text = texto;
    }

    public void CambiarTitulo(string texto)
    {
        titulo.text = texto;
    }

    public void MostrarPong(string nombreIzquierda, string nombreDerecha)
    {
        MostrarPaneles(seleccion: false, pong: true, resultadoFinal: false);

        jugadorIzquierda.text = nombreIzquierda;
        jugadorDerecha.text = nombreDerecha;

        ActualizarPong(0f, 0f, 0f, 0f, 0, 0);
    }

    public void ActualizarPong(
        float posicionIzquierda,
        float posicionDerecha,
        float pelotaX,
        float pelotaY,
        int puntosIzquierda,
        int puntosDerecha)
    {
        paletaIzquierda.anchoredPosition = new Vector2(-PaletaX, posicionIzquierda);
        paletaDerecha.anchoredPosition = new Vector2(PaletaX, posicionDerecha);
        pelota.anchoredPosition = new Vector2(pelotaX, pelotaY);

        marcador.text = puntosIzquierda + "     -     " + puntosDerecha;
    }

    public void MostrarResultado(string texto)
    {
        panelPong.SetActive(false);
        panelResultado.SetActive(true);
        resultado.text = texto;
    }

    public Button AgregarBotonRival(int orden, string texto, Action alPresionar)
    {
        GameObject objeto = CrearBoton(panelSeleccion.transform, PrefijoBotonRival + orden, texto);

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(420, 70);
        rect.anchoredPosition = new Vector2(0, -120 - orden * 90);

        Button boton = objeto.GetComponent<Button>();
        boton.onClick.AddListener(() => alPresionar());

        return boton;
    }

    public void LimpiarBotonesRivales()
    {
        for (int i = panelSeleccion.transform.childCount - 1; i >= 0; i--)
        {
            Transform hijo = panelSeleccion.transform.GetChild(i);

            if (hijo.name.StartsWith(PrefijoBotonRival))
            {
                UnityEngine.Object.Destroy(hijo.gameObject);
            }
        }
    }

    private void MostrarPaneles(bool seleccion, bool pong, bool resultadoFinal)
    {
        panelPrincipal.SetActive(true);
        panelSeleccion.SetActive(seleccion);
        panelPong.SetActive(pong);
        panelResultado.SetActive(resultadoFinal);
    }

    // ============================================================ Armado

    private void CrearCanvas()
    {
        GameObject objeto = new GameObject("Canvas_MiniJuego");

        canvas = objeto.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        objeto.AddComponent<CanvasScaler>();
        objeto.AddComponent<GraphicRaycaster>();

        UnityEngine.Object.DontDestroyOnLoad(objeto);
    }

    private void CrearInterfaz(Action alContinuar)
    {
        // Panel que cubre toda la pantalla
        panelPrincipal = CrearPanel(canvas.transform, "PanelMiniJuego");
        Estirar(panelPrincipal.GetComponent<RectTransform>());

        CrearSeleccion();
        CrearPong();
        CrearResultado(alContinuar);
    }

    private void CrearSeleccion()
    {
        panelSeleccion = CrearPanel(panelPrincipal.transform, "PanelSeleccion");
        Centrar(panelSeleccion.GetComponent<RectTransform>(), new Vector2(650, 600), Vector2.zero);

        titulo = CrearTexto(panelSeleccion.transform, "Titulo", "", 38);
        Centrar(titulo.rectTransform, new Vector2(600, 150), new Vector2(0, 180));
    }

    private void CrearPong()
    {
        panelPong = CrearPanel(panelPrincipal.transform, "PanelPong");
        Centrar(panelPong.GetComponent<RectTransform>(), new Vector2(1100, 700), Vector2.zero);

        GameObject canchaObjeto = CrearPanel(panelPong.transform, "Cancha");
        RectTransform cancha = canchaObjeto.GetComponent<RectTransform>();
        cancha.sizeDelta = new Vector2(1000, 550);
        cancha.anchoredPosition = new Vector2(0, -20);

        jugadorIzquierda = CrearTexto(panelPong.transform, "JugadorIzquierda", "", 25);
        jugadorIzquierda.rectTransform.anchoredPosition = new Vector2(-300, 300);
        jugadorIzquierda.rectTransform.sizeDelta = new Vector2(300, 50);

        jugadorDerecha = CrearTexto(panelPong.transform, "JugadorDerecha", "", 25);
        jugadorDerecha.rectTransform.anchoredPosition = new Vector2(300, 300);
        jugadorDerecha.rectTransform.sizeDelta = new Vector2(300, 50);

        marcador = CrearTexto(panelPong.transform, "Marcador", "0     -     0", 45);
        marcador.rectTransform.anchoredPosition = new Vector2(0, 290);
        marcador.rectTransform.sizeDelta = new Vector2(300, 70);

        paletaIzquierda = CrearRectangulo(cancha.transform, "PaletaIzquierda", new Vector2(25, 120));
        paletaDerecha = CrearRectangulo(cancha.transform, "PaletaDerecha", new Vector2(25, 120));
        pelota = CrearRectangulo(cancha.transform, "Pelota", new Vector2(25, 25));
    }

    private void CrearResultado(Action alContinuar)
    {
        panelResultado = CrearPanel(panelPrincipal.transform, "PanelResultado");
        Centrar(panelResultado.GetComponent<RectTransform>(), new Vector2(650, 500), Vector2.zero);

        resultado = CrearTexto(panelResultado.transform, "Resultado", "", 42);
        resultado.rectTransform.anchoredPosition = new Vector2(0, 60);
        resultado.rectTransform.sizeDelta = new Vector2(600, 250);

        GameObject botonContinuar = CrearBoton(panelResultado.transform, "Continuar", "CONTINUAR");
        RectTransform rect = botonContinuar.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(0, -140);
        rect.sizeDelta = new Vector2(350, 75);

        botonContinuar.GetComponent<Button>().onClick.AddListener(() => alContinuar());
    }

    // ============================================================ Helpers

    private static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Centrar(RectTransform rect, Vector2 tamano, Vector2 posicion)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = tamano;
        rect.anchoredPosition = posicion;
    }

    private static GameObject CrearPanel(Transform padre, string nombre)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);
        objeto.AddComponent<Image>().color = ColorPanel;
        return objeto;
    }

    private static TextMeshProUGUI CrearTexto(Transform padre, string nombre, string texto, float tamano)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);

        TextMeshProUGUI tmp = objeto.AddComponent<TextMeshProUGUI>();
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return tmp;
    }

    private static GameObject CrearBoton(Transform padre, string nombre, string texto)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);

        objeto.AddComponent<Image>().color = ColorBoton;
        objeto.AddComponent<Button>();

        TextMeshProUGUI tmp = CrearTexto(objeto.transform, "Texto", texto, 28);
        Estirar(tmp.rectTransform);

        return objeto;
    }

    private static RectTransform CrearRectangulo(Transform padre, string nombre, Vector2 tamano)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);

        objeto.AddComponent<Image>().color = Color.white;

        RectTransform rect = objeto.GetComponent<RectTransform>();
        rect.sizeDelta = tamano;
        return rect;
    }
}
