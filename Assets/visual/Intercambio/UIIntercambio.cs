using System;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz del intercambio de posiciones. Se arma por codigo: boton, lista de rivales y aviso.
/// Funciona igual en local y en red; solo cambia la fuente de datos (IFuenteIntercambio).
/// Poner una instancia en las escenas Juego y JuegoRed.
/// </summary>
public class UIIntercambio : MonoBehaviour
{
    [Header("Aspecto: arrastrar un boton existente (ej. TIRAR DADO) para copiar su estilo")]
    [SerializeField] private Button botonPlantilla;

    [Header("Boton (esquina inferior derecha, en pixeles del canvas 1920x1080)")]
    [SerializeField] private Vector2 posicionBotonIntercambio = new Vector2(-220f, 70f);
    [SerializeField] private Vector2 tamanoBotonIntercambio = new Vector2(380f, 90f);
    [SerializeField] private int tamanoLetraBoton = 28;

    private EstiloUI estilo;

    private const float SegundosAviso = 3.5f;
    private const float IntervaloRefresco = 0.2f;

    private IFuenteIntercambio fuente;
    private Canvas canvas;
    private GameObject botonObjeto;
    private Button boton;
    private Image imagenBoton;
    private TextMeshProUGUI textoBoton;
    private GameObject panelSeleccion;
    private RectTransform contenedorOpciones;
    private TextMeshProUGUI textoAviso;

    private float proximoRefresco;
    private float ocultarAvisoEn;
    private readonly List<GameObject> botonesOpciones = new List<GameObject>();

    private void Start()
    {
        bool enRed = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        fuente = enRed ? new FuenteIntercambioRed() : (IFuenteIntercambio)new FuenteIntercambioLocal();
        fuente.Aviso += MostrarAviso;

        estilo = EstiloUI.Desde(botonPlantilla);

        ConstruirInterfaz();
        Refrescar();
    }

    private void OnDestroy()
    {
        if (fuente != null)
        {
            fuente.Aviso -= MostrarAviso;
            IDisposable descartable = fuente as IDisposable;
            if (descartable != null) descartable.Dispose();
        }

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

        if (textoAviso != null && textoAviso.gameObject.activeSelf && Time.unscaledTime >= ocultarAvisoEn)
        {
            textoAviso.gameObject.SetActive(false);
        }
    }

    // ============================================================ Construccion

    private void ConstruirInterfaz()
    {
        canvas = ConstructorUI.CrearCanvas("Canvas_Intercambio", 50);

        // Boton principal
        botonObjeto = ConstructorUI.CrearBoton(canvas.transform, "BotonIntercambio", "INTERCAMBIAR POSICIÓN");
        RectTransform rectBoton = botonObjeto.GetComponent<RectTransform>();
        rectBoton.anchorMin = new Vector2(1f, 0f);
        rectBoton.anchorMax = new Vector2(1f, 0f);
        rectBoton.pivot = new Vector2(0.5f, 0.5f);
        rectBoton.sizeDelta = tamanoBotonIntercambio;
        rectBoton.anchoredPosition = posicionBotonIntercambio;

        boton = botonObjeto.GetComponent<Button>();
        imagenBoton = botonObjeto.GetComponent<Image>();
        textoBoton = botonObjeto.GetComponentInChildren<TextMeshProUGUI>();
        if (estilo != null) estilo.AplicarABoton(botonObjeto);
        AjustarTextoEnMarco(textoBoton, tamanoLetraBoton, 14f);
        boton.onClick.AddListener(AlPulsarBoton);

        // Panel de seleccion
        panelSeleccion = ConstructorUI.CrearPanel(canvas.transform, "PanelIntercambio");
        if (estilo != null && estilo.AplicarFondo(panelSeleccion.GetComponent<Image>()))
        {
            panelSeleccion.GetComponent<Image>().color = new Color(0.85f, 0.85f, 0.85f, 1f);
        }
        ConstructorUI.Centrar(panelSeleccion.GetComponent<RectTransform>(), new Vector2(620, 520), Vector2.zero);

        TextMeshProUGUI titulo = ConstructorUI.CrearTexto(
            panelSeleccion.transform, "Titulo", "¿Con quién intercambiar?", 36);
        ConstructorUI.Centrar(titulo.rectTransform, new Vector2(580, 70), new Vector2(0, 205));

        GameObject contenedor = new GameObject("Opciones");
        contenedor.transform.SetParent(panelSeleccion.transform, false);
        contenedorOpciones = contenedor.AddComponent<RectTransform>();
        ConstructorUI.Centrar(contenedorOpciones, new Vector2(560, 300), new Vector2(0, 20));

        GameObject cancelar = ConstructorUI.CrearBoton(panelSeleccion.transform, "Cancelar", "CANCELAR");
        ConstructorUI.Centrar(cancelar.GetComponent<RectTransform>(), new Vector2(260, 65), new Vector2(0, -210));
        if (estilo != null) estilo.AplicarABoton(cancelar);
        AjustarTextoEnMarco(cancelar.GetComponentInChildren<TextMeshProUGUI>(), 28f, 12f);
        cancelar.GetComponent<Button>().onClick.AddListener(() => panelSeleccion.SetActive(false));

        panelSeleccion.SetActive(false);

        // Aviso
        textoAviso = ConstructorUI.CrearTexto(canvas.transform, "Aviso", "", 34);
        RectTransform rectAviso = textoAviso.rectTransform;
        rectAviso.anchorMin = new Vector2(0.5f, 1f);
        rectAviso.anchorMax = new Vector2(0.5f, 1f);
        rectAviso.pivot = new Vector2(0.5f, 1f);
        rectAviso.sizeDelta = new Vector2(1400, 80);
        rectAviso.anchoredPosition = new Vector2(0, -40);
        textoAviso.gameObject.SetActive(false);
    }

    /// <summary>El texto queda dentro del marco del sprite (con margen) y se achica si no entra.</summary>
    private static void AjustarTextoEnMarco(TextMeshProUGUI texto, float tamanoMax, float tamanoMin)
    {
        RectTransform rect = texto.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(28f, 14f);
        rect.offsetMax = new Vector2(-28f, -14f);

        texto.enableWordWrapping = true;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamanoMin;
        texto.fontSizeMax = tamanoMax;
        texto.alignment = TextAlignmentOptions.Center;
    }

    // ============================================================ Refresco

    private void Refrescar()
    {
        EstadoIntercambio estado = fuente.Consultar();

        botonObjeto.SetActive(estado.Visible);

        if (!estado.Visible)
        {
            panelSeleccion.SetActive(false);
            return;
        }

        boton.interactable = estado.Habilitado;
        if (estilo != null && estilo.TieneSprite)
        {
            imagenBoton.color = estado.Habilitado ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
        }
        else
        {
            imagenBoton.color = estado.Habilitado ? ConstructorUI.ColorBoton : ConstructorUI.ColorBotonDeshabilitado;
        }
        textoBoton.text = estado.YaUsado ? "INTERCAMBIO USADO" : "INTERCAMBIAR POSICIÓN";

        // Si deja de ser posible usarlo (cambio el turno, por ejemplo), cierra la lista.
        if (!estado.Habilitado && panelSeleccion.activeSelf)
        {
            panelSeleccion.SetActive(false);
        }
    }

    private void AlPulsarBoton()
    {
        EstadoIntercambio estado = fuente.Consultar();
        if (!estado.Habilitado) return;

        ArmarOpciones(estado);
        panelSeleccion.SetActive(true);
    }

    private void ArmarOpciones(EstadoIntercambio estado)
    {
        for (int i = 0; i < botonesOpciones.Count; i++)
        {
            Destroy(botonesOpciones[i]);
        }
        botonesOpciones.Clear();

        const float alto = 65f;
        const float separacion = 15f;
        float y = 110f;

        foreach (OpcionIntercambio opcion in estado.Opciones)
        {
            GameObject objeto = ConstructorUI.CrearBoton(
                contenedorOpciones, "Opcion" + opcion.IndiceJugador,
                opcion.Nombre + "  (casillero " + opcion.Casillero + ")");

            if (estilo != null) estilo.AplicarABoton(objeto);
            AjustarTextoEnMarco(objeto.GetComponentInChildren<TextMeshProUGUI>(), 28f, 12f);
            ConstructorUI.Centrar(objeto.GetComponent<RectTransform>(), new Vector2(540, alto), new Vector2(0, y));
            y -= alto + separacion;

            int indice = opcion.IndiceJugador;
            objeto.GetComponent<Button>().onClick.AddListener(() => AlElegirObjetivo(indice));
            botonesOpciones.Add(objeto);
        }
    }

    private void AlElegirObjetivo(int indiceObjetivo)
    {
        panelSeleccion.SetActive(false);
        fuente.Solicitar(indiceObjetivo);
    }

    private void MostrarAviso(string mensaje)
    {
        if (textoAviso == null || string.IsNullOrEmpty(mensaje)) return;

        textoAviso.text = mensaje;
        textoAviso.gameObject.SetActive(true);
        ocultarAvisoEn = Time.unscaledTime + SegundosAviso;
        MusicManager.Instancia?.ReproducirIntercambio();
        MusicManager.Instancia?.ReproducirDado();
    }


}
