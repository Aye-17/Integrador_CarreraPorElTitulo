using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instancia { get; private set; }

    [Header("Música de fondo")]
    [SerializeField] private AudioClip musicaFondo;
    [Range(0f, 1f)] [SerializeField] private float volumenMusica = 0.4f;

    [Header("Efectos de sonido (opcionales)")]
    [SerializeField] private AudioClip sonidoBoton;
    [SerializeField] private AudioClip sonidoDado;
    [SerializeField] private AudioClip sonidoCorrecto;
    [SerializeField] private AudioClip sonidoIncorrecto;
    [SerializeField] private AudioClip sonidoIntercambio;
    [SerializeField] private AudioClip sonidoEventoGlobal;
    [SerializeField] private AudioClip sonidoVictoria;
    [Range(0f, 1f)] [SerializeField] private float volumenEfectos = 0.8f;

    private AudioSource fuenteMusica;
    private AudioSource fuenteEfectos;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);

        ConfigurarFuentes();

        if (musicaFondo != null)
        {
            CambiarMusica(musicaFondo);
        }
    }

    private void ConfigurarFuentes()
    {
        // Usa el AudioSource que ya tenia el objeto, o crea uno nuevo
        fuenteMusica = GetComponent<AudioSource>();
        if (fuenteMusica == null)
        {
            fuenteMusica = gameObject.AddComponent<AudioSource>();
        }

        fuenteMusica.loop = true;
        fuenteMusica.playOnAwake = false;
        fuenteMusica.volume = volumenMusica;

        // Crea un segundo AudioSource exclusivo para efectos (para que no corten la musica)
        fuenteEfectos = gameObject.AddComponent<AudioSource>();
        fuenteEfectos.loop = false;
        fuenteEfectos.playOnAwake = false;
        fuenteEfectos.volume = volumenEfectos;
    }

    public void CambiarMusica(AudioClip nuevaCancion)
    {
        if (nuevaCancion == null) return;
        if (fuenteMusica.clip == nuevaCancion && fuenteMusica.isPlaying) return;

        fuenteMusica.clip = nuevaCancion;
        fuenteMusica.volume = volumenMusica;
        fuenteMusica.Play();
    }

    public void ReproducirEfecto(AudioClip clip)
    {
        if (clip == null || fuenteEfectos == null) return;
        fuenteEfectos.PlayOneShot(clip, volumenEfectos);
    }

    // Metodos directos para llamar desde cualquier script o boton
    public void ReproducirBoton() => ReproducirEfecto(sonidoBoton);
    public void ReproducirDado() => ReproducirEfecto(sonidoDado);
    public void ReproducirCorrecto() => ReproducirEfecto(sonidoCorrecto);
    public void ReproducirIncorrecto() => ReproducirEfecto(sonidoIncorrecto);
    public void ReproducirIntercambio() => ReproducirEfecto(sonidoIntercambio);
    public void ReproducirEventoGlobal() => ReproducirEfecto(sonidoEventoGlobal);
    public void ReproducirVictoria() => ReproducirEfecto(sonidoVictoria);
}