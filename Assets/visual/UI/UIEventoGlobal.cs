using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartel que anuncia los eventos globales (Verano / Invierno) e indicador mientras estan activos.
/// Se arma por codigo. Detecta el cambio de evento consultando la fuente (local o red).
/// Poner una instancia en las escenas Juego y JuegoRed.
/// </summary>
public class UIEventoGlobal : MonoBehaviour
{
    [Header("Aspecto: arrastrar un boton existente (ej. TIRAR DADO) para copiar su estilo")]
    [SerializeField] private Button botonPlantilla;

    [Header("Cartel (centro, debajo del panel de estadisticas)")]
    [SerializeField] private Vector2 posicionCartel = new Vector2(0f, -290f);
    [SerializeField] private Vector2 tamanoCartel = new Vector2(900f, 170f);

    [Header("Indicador (derecha, debajo del panel de estadisticas)")]
    [SerializeField] private Vector2 posicionIndicador = new Vector2(-30f, -290f);
    [SerializeField] private Vector2 tamanoIndicador = new Vector2(400f, 60f);

    private EstiloUI estilo;

    private const float SegundosCartel = 4.5f;
    private const float IntervaloRefresco = 0.2f;

    private static readonly Color ColorVerano = new Color(0.95f, 0.55f, 0.1f, 0.97f);
    private static readonly Color ColorInvierno = new Color(0.2f, 0.5f, 0.9f, 0.97f);

    private IFuenteEventos fuente;
    private TipoEventoGlobal anterior = TipoEventoGlobal.Ninguno;
    private float proximoRefresco;
    private float ocultarCartelEn;

    private Canvas canvas;
    private GameObject cartel;
    private Image fondoCartel;
    private TextMeshProUGUI tituloCartel;
    private TextMeshProUGUI textoCartel;
    private GameObject indicador;
    private Image fondoIndicador;
    private TextMeshProUGUI textoIndicador;

    private void Start()
    {
        bool enRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        fuente = enRed ? new FuenteEventosRed() : (IFuenteEventos)new FuenteEventosLocal();

        estilo = EstiloUI.Desde(botonPlantilla);

        ConstruirInterfaz();
    }

    private void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void Update()
    {
        if (fuente == null) return;

        if (Time.unscaledTime >= proximoRefresco)
        {
            proximoRefresco = Time.unscaledTime + IntervaloRefresco;
            Refrescar();
        }

        if (cartel != null && cartel.activeSelf && Time.unscaledTime >= ocultarCartelEn)
        {
            cartel.SetActive(false);
        }
    }

    private void ConstruirInterfaz()
    {
        canvas = ConstructorUI.CrearCanvas("Canvas_EventoGlobal", 60);

        // Cartel de anuncio (centro, parte alta)
        cartel = ConstructorUI.CrearPanel(canvas.transform, "CartelEvento");
        fondoCartel = cartel.GetComponent<Image>();
        fondoCartel.raycastTarget = false;
        RectTransform rectCartel = cartel.GetComponent<RectTransform>();
        rectCartel.anchorMin = new Vector2(0.5f, 1f);
        rectCartel.anchorMax = new Vector2(0.5f, 1f);
        rectCartel.pivot = new Vector2(0.5f, 1f);
        rectCartel.sizeDelta = tamanoCartel;
        rectCartel.anchoredPosition = posicionCartel;

        tituloCartel = ConstructorUI.CrearTexto(cartel.transform, "Titulo", "", 52);
        ConstructorUI.Centrar(tituloCartel.rectTransform, new Vector2(860, 70), new Vector2(0, 45));

        textoCartel = ConstructorUI.CrearTexto(cartel.transform, "Descripcion", "", 26);
        ConstructorUI.Centrar(textoCartel.rectTransform, new Vector2(860, 80), new Vector2(0, -35));
        textoCartel.enableAutoSizing = true;
        textoCartel.fontSizeMin = 14f;
        textoCartel.fontSizeMax = 26f;
        if (estilo != null)
        {
            estilo.AplicarFondo(fondoCartel);
            estilo.AplicarTexto(tituloCartel);
            estilo.AplicarTexto(textoCartel);
        }

        cartel.SetActive(false);

        // Indicador permanente mientras dura el evento (esquina superior derecha)
        indicador = ConstructorUI.CrearPanel(canvas.transform, "IndicadorEvento");
        fondoIndicador = indicador.GetComponent<Image>();
        fondoIndicador.raycastTarget = false;
        RectTransform rectInd = indicador.GetComponent<RectTransform>();
        rectInd.anchorMin = new Vector2(1f, 1f);
        rectInd.anchorMax = new Vector2(1f, 1f);
        rectInd.pivot = new Vector2(1f, 1f);
        rectInd.sizeDelta = tamanoIndicador;
        rectInd.anchoredPosition = posicionIndicador;

        textoIndicador = ConstructorUI.CrearTexto(indicador.transform, "Texto", "", 24);
        ConstructorUI.Estirar(textoIndicador.rectTransform);
        if (estilo != null)
        {
            estilo.AplicarFondo(fondoIndicador);
            estilo.AplicarTexto(textoIndicador);
        }

        indicador.SetActive(false);
    }

    private void Refrescar()
    {
        TipoEventoGlobal actual = fuente.Consultar();

        if (actual != anterior)
        {
            if (actual != TipoEventoGlobal.Ninguno)
            {
                MostrarCartel(actual, MensajesEventosGlobales.Titulo(actual),
                    MensajesEventosGlobales.Descripcion(actual));
            }
            else
            {
                MostrarCartel(anterior, "FIN DEL " + MensajesEventosGlobales.Titulo(anterior),
                    MensajesEventosGlobales.Fin(anterior));
            }

            anterior = actual;
        }

        indicador.SetActive(actual != TipoEventoGlobal.Ninguno);

        if (actual != TipoEventoGlobal.Ninguno)
        {
            textoIndicador.text = MensajesEventosGlobales.Indicador(actual);
            fondoIndicador.color = ColorDe(actual);
        }
    }

    private void MostrarCartel(TipoEventoGlobal tipo, string titulo, string descripcion)
    {
        tituloCartel.text = titulo;
        textoCartel.text = descripcion;
        fondoCartel.color = ColorDe(tipo);
        cartel.SetActive(true);
        ocultarCartelEn = Time.unscaledTime + SegundosCartel;
    }

    private Color ColorDe(TipoEventoGlobal tipo)
    {
        Color color = tipo == TipoEventoGlobal.Verano ? ColorVerano : ColorInvierno;

        // Con el sprite del juego, el color solo tine el fondo para no perder el dibujo.
        if (estilo != null && estilo.TieneSprite)
        {
            return Color.Lerp(Color.white, color, 0.6f);
        }

        return color;
    }
}
