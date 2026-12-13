using UnityEngine;

/// <summary>
/// Lee los JSON de preguntas con JsonUtility (parte de Unity).
/// Lo comparten la UI local y el servidor de red, que antes lo repetian.
/// </summary>
public static class CargadorPreguntas
{
    public static BancoPreguntas CargarNormales(TextAsset archivo, string origen)
    {
        if (archivo == null)
        {
            Debug.LogError($"[{origen}] Falta Preguntas.json.");
            return null;
        }

        BancoPreguntas banco = JsonUtility.FromJson<BancoPreguntas>(archivo.text);

        if (banco == null || banco.preguntas == null || banco.preguntas.Length == 0)
        {
            Debug.LogError($"[{origen}] El banco de preguntas es inválido.");
        }

        return banco;
    }

    public static BancoPreguntasJuegos CargarJuegos(TextAsset archivo, string origen)
    {
        if (archivo == null)
        {
            Debug.LogError($"[{origen}] Falta PreguntasJuegos.json.");
            return null;
        }

        BancoPreguntasJuegos banco = JsonUtility.FromJson<BancoPreguntasJuegos>(archivo.text);

        if (banco == null || banco.preguntasjuegos == null || banco.preguntasjuegos.Length == 0)
        {
            Debug.LogError($"[{origen}] El banco de preguntas de juegos es inválido.");
        }

        return banco;
    }
}
