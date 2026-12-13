using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pantalla de preguntas del modo local. Implementa IPreguntaView:
/// muestra la pregunta, corre el temporizador y avisa que opcion se eligio.
/// </summary>
public class UIPreguntas : MonoBehaviour, IPreguntaView
{
    public static UIPreguntas Instancia;

    [Header("UI Elements")]
    public GameObject panelPregunta;
    public TextMeshProUGUI textoPregunta;
    public TextMeshProUGUI textoTemporizador;
    public Button[] botonesOpciones;

    [Header("Datos")]
    public TextAsset archivoJson;
    public TextAsset archivoJsonJuegos;

    [Header("Temporizador")]
    public float tiempoPorPregunta = 15f;

    private BancoPreguntas banco;
    private BancoPreguntasJuegos bancoPreguntasJuegos;
    private PreguntaPresenter presentador;

    private Coroutine coroutineTemporizador;
    private bool respuestaProcesada;

    public event Action<int> OpcionSeleccionada;
    public event Action<Jugador, bool> RespuestaProcesada;

    private void Awake()
    {
        Instancia = this;

        panelPregunta.SetActive(false);

        banco = CargadorPreguntas.CargarNormales(archivoJson, nameof(UIPreguntas));
        bancoPreguntasJuegos = CargadorPreguntas.CargarJuegos(archivoJsonJuegos, nameof(UIPreguntas));

        presentador = new PreguntaPresenter(this, banco);
        presentador.RespuestaProcesada += NotificarRespuesta;
    }

    // ---------------------------------------------------------- Mostrar

    /// <returns>false si no habia preguntas para mostrar.</returns>
    public bool MostrarPregunta(Jugador jugador)
    {
        return MostrarPregunta(jugador, TipoCasillero.Pregunta);
    }

    /// <returns>false si no habia preguntas para mostrar.</returns>
    public bool MostrarPregunta(Jugador jugador, TipoCasillero tipoCasillero)
    {
        respuestaProcesada = false;

        bool esDeJuegos = tipoCasillero == TipoCasillero.PreguntaJuego;

        PreguntaData[] preguntas = esDeJuegos
            ? bancoPreguntasJuegos?.preguntasjuegos
            : banco?.preguntas;

        if (preguntas == null || preguntas.Length == 0)
        {
            Debug.LogError(
                esDeJuegos
                    ? "[UIPreguntas] No hay preguntas de juegos disponibles."
                    : "[UIPreguntas] No hay preguntas disponibles.");
            return false;
        }

        return presentador.MostrarPregunta(jugador, preguntas);
    }

    public void MostrarPreguntaEnPantalla(PreguntaData pregunta)
    {
        textoPregunta.text = pregunta.texto;

        for (int i = 0; i < botonesOpciones.Length; i++)
        {
            Button boton = botonesOpciones[i];

            if (i >= pregunta.opciones.Length)
            {
                boton.gameObject.SetActive(false);
                continue;
            }

            int indiceRespuesta = i;

            boton.gameObject.SetActive(true);
            boton.GetComponentInChildren<TextMeshProUGUI>().text = pregunta.opciones[i];
            boton.onClick.RemoveAllListeners();
            boton.onClick.AddListener(() => SeleccionarOpcion(indiceRespuesta));
        }

        panelPregunta.SetActive(true);

        IniciarTemporizador();
    }

    public void OcultarPregunta()
    {
        DetenerTemporizador();
        panelPregunta.SetActive(false);
    }

    // --------------------------------------------------------- Respuestas

    private void SeleccionarOpcion(int indiceRespuesta)
    {
        if (respuestaProcesada) return;

        respuestaProcesada = true;

        DetenerTemporizador();

        OpcionSeleccionada?.Invoke(indiceRespuesta);
    }

    private void NotificarRespuesta(Jugador jugador, bool respuestaCorrecta)
    {
        RespuestaProcesada?.Invoke(jugador, respuestaCorrecta);
    }

    // -------------------------------------------------------- Temporizador

    private void IniciarTemporizador()
    {
        DetenerTemporizador();

        if (textoTemporizador != null)
        {
            textoTemporizador.text = "TIEMPO: " + Mathf.CeilToInt(tiempoPorPregunta);
        }

        coroutineTemporizador = StartCoroutine(TemporizadorPregunta());
    }

    private void DetenerTemporizador()
    {
        if (coroutineTemporizador != null)
        {
            StopCoroutine(coroutineTemporizador);
            coroutineTemporizador = null;
        }
    }

    private IEnumerator TemporizadorPregunta()
    {
        float tiempoRestante = tiempoPorPregunta;

        while (tiempoRestante > 0f)
        {
            if (textoTemporizador != null)
            {
                textoTemporizador.text = "TIEMPO: " + Mathf.CeilToInt(tiempoRestante);
            }

            yield return null;

            tiempoRestante -= Time.deltaTime;
        }

        if (respuestaProcesada) yield break;

        respuestaProcesada = true;

        if (textoTemporizador != null)
        {
            textoTemporizador.text = "TIEMPO: 0";
        }

        OpcionSeleccionada?.Invoke(-1);

        coroutineTemporizador = null;
    }
}
