using UnityEngine;

/// <summary>Mantiene este objeto al cambiar de escena (para que la red siga activa).</summary>
public class RedPersistente : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
}
