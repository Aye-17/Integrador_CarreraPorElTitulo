using System;
using System.Collections;
using UnityEngine;

/// <summary>Ficha 3D de un jugador: se mueve casillero por casillero sobre la ruta.</summary>
public class FichaVisual : MonoBehaviour
{
    private const float DistanciaLlegada = 0.01f;

    [Header("Movimiento")]
    public float velocidadMovimiento = 5.0f;

    [Header("Desplazamiento (Evitar choques)")]
    public Vector3 offsetFicha;

    public int PosicionActualVisual { get; private set; } = 0;

    public void MoverAIndice(int indiceDestino, Vector3[] posiciones, Action alTerminarMovimiento = null)
    {
        if (posiciones == null || posiciones.Length == 0)
        {
            alTerminarMovimiento?.Invoke();
            return;
        }

        indiceDestino = Mathf.Clamp(indiceDestino, 0, posiciones.Length - 1);

        StopAllCoroutines();
        StartCoroutine(CorrutinaMoverAIndice(indiceDestino, posiciones, alTerminarMovimiento));
    }

    public void SincronizarPosicion(int indice, Vector3[] posiciones)
    {
        if (posiciones == null || posiciones.Length == 0) return;

        indice = Mathf.Clamp(indice, 0, posiciones.Length - 1);

        StopAllCoroutines();

        PosicionActualVisual = indice;
        transform.position = posiciones[indice] + offsetFicha;
    }

    public void MoverAdelante(int pasos, Vector3[] posiciones)
    {
        if (posiciones == null || posiciones.Length == 0) return;

        int destino = Mathf.Clamp(PosicionActualVisual + pasos, 0, posiciones.Length - 1);

        MoverAIndice(destino, posiciones, null);
    }

    private IEnumerator CorrutinaMoverAIndice(int indiceDestino, Vector3[] posiciones, Action alTerminarMovimiento)
    {
        if (PosicionActualVisual == indiceDestino)
        {
            // Ya estaba en ese casillero: solo se acomoda en su lugar.
            yield return IrAPosicion(posiciones[indiceDestino] + offsetFicha);
        }
        else
        {
            int direccion = PosicionActualVisual < indiceDestino ? 1 : -1;

            while (PosicionActualVisual != indiceDestino)
            {
                PosicionActualVisual += direccion;
                yield return IrAPosicion(posiciones[PosicionActualVisual] + offsetFicha);
            }
        }

        alTerminarMovimiento?.Invoke();
    }

    private IEnumerator IrAPosicion(Vector3 destino)
    {
        while (Vector3.Distance(transform.position, destino) > DistanciaLlegada)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                destino,
                velocidadMovimiento * Time.deltaTime);

            yield return null;
        }

        transform.position = destino;
    }
}
