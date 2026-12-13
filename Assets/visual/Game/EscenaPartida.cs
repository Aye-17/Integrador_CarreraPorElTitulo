using System;
using UnityEngine;

/// <summary>
/// Acceso a los objetos 3D de la escena: ruta, fichas, camara y dado.
/// Es la unica clase que sabe como se mueve algo en pantalla.
/// </summary>
public class EscenaPartida
{
    private readonly FichaVisual[] fichas;
    private readonly CamaraSigue camara;
    private readonly DadoVisual dado;
    private readonly Vector3[] ruta;

    public int CantidadCasilleros => ruta.Length;

    public EscenaPartida(Transform contenedorCasillas, FichaVisual[] fichas, CamaraSigue camara, DadoVisual dado)
    {
        this.fichas = fichas;
        this.camara = camara;
        this.dado = dado;

        ruta = new Vector3[contenedorCasillas.childCount];
        for (int i = 0; i < ruta.Length; i++)
        {
            ruta[i] = contenedorCasillas.GetChild(i).position;
        }
    }

    public void ActivarFicha(int indice, bool activa)
    {
        if (TieneFicha(indice))
        {
            fichas[indice].gameObject.SetActive(activa);
        }
    }

    public void ActivarFichas(int cantidadActivas)
    {
        for (int i = 0; i < fichas.Length; i++)
        {
            if (fichas[i] != null)
            {
                fichas[i].gameObject.SetActive(i < cantidadActivas);
            }
        }
    }

    public bool FichaActiva(int indice)
    {
        return TieneFicha(indice) && fichas[indice].gameObject.activeSelf;
    }

    public void ColocarFicha(int indice, int casillero)
    {
        if (!TieneFicha(indice) || ruta.Length == 0) return;
        fichas[indice].SincronizarPosicion(casillero, ruta);
    }

    public void MoverFicha(int indice, int casillero, Action alTerminar)
    {
        if (!TieneFicha(indice) || ruta.Length == 0)
        {
            alTerminar?.Invoke();
            return;
        }

        casillero = Mathf.Clamp(casillero, 0, ruta.Length - 1);
        fichas[indice].MoverAIndice(casillero, ruta, alTerminar);
    }

    public void EnfocarCamara(int indice)
    {
        if (camara == null)
        {
            Debug.LogWarning("[Cámara] GameManager no tiene asignado 'Camara Principal Script'.");
            return;
        }

        if (!TieneFicha(indice))
        {
            Debug.LogWarning($"[Cámara] No hay ficha en el índice {indice} de 'Fichas Visuales 3D'.");
            return;
        }

        camara.SeguirJugador(fichas[indice].transform);
        Debug.Log($"[Cámara] Siguiendo a '{fichas[indice].name}' (índice {indice}).");
    }

    public void LanzarDado(int indice, int resultado, Action alTerminar)
    {
        if (dado == null)
        {
            Debug.LogWarning("[Dado] GameManager no tiene asignado 'Dado Visual'.");
            alTerminar?.Invoke();
            return;
        }

        if (!dado.gameObject.activeSelf)
        {
            dado.gameObject.SetActive(true);
        }

        Transform objetivo = TieneFicha(indice) ? fichas[indice].transform : null;
        dado.Lanzar(resultado, objetivo, alTerminar);
        Debug.Log($"[Dado] Lanzando un {resultado} sobre '{(objetivo != null ? objetivo.name : "ninguna ficha")}'.");
    }

    private bool TieneFicha(int indice)
    {
        return indice >= 0 && indice < fichas.Length && fichas[indice] != null;
    }
}
