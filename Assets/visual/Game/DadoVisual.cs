using System;
using System.Collections;
using UnityEngine;

/// <summary>Dado 3D: gira siguiendo al jugador y aterriza mostrando la cara del resultado.</summary>
public class DadoVisual : MonoBehaviour
{
    [Header("Rotaciones Finales (X, Y, Z)")]
    public Vector3 cara1;
    public Vector3 cara2;
    public Vector3 cara3 = new Vector3(90, 0, 0);
    public Vector3 cara4;
    public Vector3 cara5 = new Vector3(0, 0, 0);
    public Vector3 cara6;

    [Header("Ajustes de Posición y Animación")]
    [Tooltip("X: Derecha/Izquierda, Y: Arriba/Abajo, Z: Adelante/Atrás")]
    public Vector3 offsetDesdeJugador = new Vector3(2f, 1f, 0f);

    public float duracionGiro = 1.5f;
    public float velocidadGiroAleatorio = 1200f;
    public float tiempoLectura = 1.2f;

    private void Awake()
    {
        // El dado puede tener varias partes (cubo y puntos separados): todas visibles.
        foreach (Renderer render in GetComponentsInChildren<Renderer>(true))
        {
            render.enabled = true;
        }
    }

    private void Start()
    {
        // En reposo el dado no se ve: solo aparece mientras se lanza, junto a la ficha.
        if (!enTirada) gameObject.SetActive(false);
    }

    private bool enTirada;

    public void Lanzar(int resultado, Transform objetivo, Action alTerminar)
    {
        StopAllCoroutines();
        enTirada = true;
        SeguirObjetivo(objetivo);
        StartCoroutine(RutinaGirarDado(resultado, objetivo, alTerminar));
    }

    private IEnumerator RutinaGirarDado(int resultado, Transform objetivo, Action alTerminar)
    {
        // 1. Giro caotico siguiendo al jugador
        float tiempoAnimacion = 0f;

        while (tiempoAnimacion < duracionGiro)
        {
            tiempoAnimacion += Time.deltaTime;

            SeguirObjetivo(objetivo);
            transform.Rotate(Vector3.one * (velocidadGiroAleatorio * Time.deltaTime));

            yield return null;
        }

        // 2. Aterrizaje en la cara del resultado
        transform.rotation = Quaternion.Euler(ObtenerRotacionParaCara(resultado));
        SeguirObjetivo(objetivo);

        // 3. Tiempo para leer el numero
        yield return new WaitForSeconds(tiempoLectura);

        // 4. Terminar: se oculta antes de avisar
        enTirada = false;
        gameObject.SetActive(false);
        alTerminar?.Invoke();
    }

    private void SeguirObjetivo(Transform objetivo)
    {
        if (objetivo != null)
        {
            transform.position = objetivo.position + offsetDesdeJugador;
        }
    }

    private Vector3 ObtenerRotacionParaCara(int resultado)
    {
        switch (resultado)
        {
            case 1: return cara1;
            case 2: return cara2;
            case 3: return cara3;
            case 4: return cara4;
            case 5: return cara5;
            case 6: return cara6;
            default: return Vector3.zero;
        }
    }
}
