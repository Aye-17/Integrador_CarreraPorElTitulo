using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Textos de la partida local: turno, estadisticas de cada jugador y mensajes
/// de resultado. El cartel de la biblioteca vive en CartelBiblioteca.
/// </summary>
public class UIJuego : MonoBehaviour
{
    public static UIJuego Instancia;

    private const string PrefijoNombre = "Jugador ";
    private const string RutaCartelEnEditor = "Assets/visual/ir a la biblioteca.png";

    private static readonly string[] Simbolos =
    {
        "<color=#E53935>●</color>",
        "<color=#1E88E5>●</color>",
        "<color=#43A047>●</color>",
        "<color=#FDD835>●</color>"
    };

    [Header("Turno actual")]
    public TextMeshProUGUI textoTurno;

    [Header("Jugadores")]
    public TextMeshProUGUI textoRojo;
    public TextMeshProUGUI textoAzul;
    public TextMeshProUGUI textoVerde;
    public TextMeshProUGUI textoAmarillo;

    [Header("Resultado de pregunta")]
    public GameObject cuadroResultado;
    public TextMeshProUGUI textoResultado;

    [SerializeField] private Texture2D cartelIrABiblioteca;

    private CartelBiblioteca cartelBiblioteca;

    private void Awake()
    {
        Instancia = this;

        if (cuadroResultado != null)
        {
            cuadroResultado.SetActive(false);
        }

        CrearCartelBiblioteca();
    }

    // -------------------------------------------------------------- Biblioteca

    private void CrearCartelBiblioteca()
    {
#if UNITY_EDITOR
        if (cartelIrABiblioteca == null)
        {
            cartelIrABiblioteca = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(RutaCartelEnEditor);
        }
#endif

        if (cartelIrABiblioteca == null)
        {
            Debug.LogError($"[UIJuego] No se encontró la imagen '{RutaCartelEnEditor}'.");
            return;
        }

        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;

        if (canvas == null)
        {
            Debug.LogError("[UIJuego] No se encontró un Canvas para mostrar el cartel.");
            return;
        }

        TMP_Text fuenteReferencia = textoResultado != null ? textoResultado : textoTurno;

        cartelBiblioteca = new CartelBiblioteca(canvas, cartelIrABiblioteca, fuenteReferencia);
    }

    public void MostrarCartelIrABiblioteca(Action alAceptar = null)
    {
        if (cartelBiblioteca == null)
        {
            Debug.LogError("[UIJuego] No se pudo crear el cartel de biblioteca.");
            alAceptar?.Invoke();
            return;
        }

        cartelBiblioteca.Mostrar(alAceptar);
    }

    public void MostrarIntentoBiblioteca(Jugador jugador, int resultadoDado)
    {
        if (jugador == null || textoResultado == null) return;

        textoResultado.text =
            $"{ObtenerNombreCorto(jugador.Nombre)} sacó {resultadoDado} " +
            $"en la biblioteca ({jugador.IntentosDeSalirBiblioteca}/{ReglasJuego.MaximoIntentosBiblioteca}).";
    }

    // ------------------------------------------------------------ Interfaz

    public void ActualizarInterfaz()
    {
        if (GameManager.Instancia == null) return;

        Jugador jugadorActual = GameManager.Instancia.ObtenerJugadorActual();

        if (jugadorActual != null)
        {
            ActualizarTurno(jugadorActual);
        }

        TextMeshProUGUI[] textos = { textoRojo, textoAzul, textoVerde, textoAmarillo };

        for (int i = 0; i < textos.Length; i++)
        {
            ActualizarJugador(GameManager.Instancia.ObtenerJugador(i), textos[i]);
        }
    }

    private void ActualizarTurno(Jugador jugador)
    {
        if (textoTurno == null) return;

        textoTurno.text = $"TURNO DE: {ObtenerSimbolo(jugador.Id)} {ObtenerNombreCorto(jugador.Nombre)}";
    }

    private void ActualizarJugador(Jugador jugador, TextMeshProUGUI texto)
    {
        if (jugador == null || texto == null) return;

        int vueltasTotales = GameManager.Instancia.ObtenerVueltasTotales();

        texto.text =
            $"{ObtenerSimbolo(jugador.Id)} {ObtenerNombreCorto(jugador.Nombre)}\n" +
            $"{jugador.RespuestasCorrectas} {TextoRespuestas(jugador.RespuestasCorrectas)}\n" +
            $"Vuelta {jugador.RondaActual}/{vueltasTotales}";
    }

    // ------------------------------------------------------------ Mensajes

    public void MostrarResultado(Jugador jugador, bool respuestaCorrecta)
    {
        if (jugador == null) return;

        string accion = respuestaCorrecta ? "respondió correctamente" : "respondió incorrectamente";

        if (MostrarMensaje($"{ObtenerSimbolo(jugador.Id)} {ObtenerNombreCorto(jugador.Nombre)} {accion}"))
        {
            ActualizarInterfaz();
        }

        if (respuestaCorrecta)
            MusicManager.Instancia?.ReproducirCorrecto();
        else
            MusicManager.Instancia?.ReproducirIncorrecto();
        
    }

    public void MostrarMovimientoEspecial(Jugador jugador, int cantidadCasilleros)
    {
        if (jugador == null) return;

        string sujeto = $"{ObtenerSimbolo(jugador.Id)} {ObtenerNombreCorto(jugador.Nombre)}";
        string mensaje = null;

        if (cantidadCasilleros > 0)
        {
            mensaje = $"{sujeto} avanza {cantidadCasilleros} {TextoCasilleros(cantidadCasilleros)}.";
        }
        else if (cantidadCasilleros < 0)
        {
            int retroceso = Math.Abs(cantidadCasilleros);
            mensaje = $"{sujeto} retrocede {retroceso} {TextoCasilleros(retroceso)}.";
        }

        if (mensaje == null || MostrarMensaje(mensaje))
        {
            ActualizarInterfaz();
        }
    }

    public void MostrarPenalizacion(Jugador jugador)
    {
        if (jugador == null) return;

        string mensaje =
            $"{ObtenerSimbolo(jugador.Id)} {ObtenerNombreCorto(jugador.Nombre)} " +
            "está penalizado y pierde un turno";

        if (MostrarMensaje(mensaje))
        {
            ActualizarInterfaz();
        }
    }

    /// <returns>false si no hay donde mostrar el texto.</returns>
    private bool MostrarMensaje(string mensaje)
    {
        if (cuadroResultado != null)
        {
            cuadroResultado.SetActive(true);
        }

        if (textoResultado == null) return false;

        textoResultado.text = mensaje;
        return true;
    }

    // ------------------------------------------------------------- Formato

    private static string ObtenerNombreCorto(string nombreCompleto)
    {
        if (nombreCompleto.StartsWith(PrefijoNombre))
        {
            return nombreCompleto.Substring(PrefijoNombre.Length).ToUpper();
        }

        return nombreCompleto.ToUpper();
    }

    private static string ObtenerSimbolo(int id)
    {
        return id >= 1 && id <= Simbolos.Length ? Simbolos[id - 1] : "●";
    }

    private static string TextoRespuestas(int cantidad)
    {
        return cantidad == 1 ? "respuesta" : "respuestas";
    }

    private static string TextoCasilleros(int cantidad)
    {
        return cantidad == 1 ? "casillero" : "casilleros";
    }
}
