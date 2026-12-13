using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Botones del menu principal: modo, cantidad de jugadores y cambio de escena.</summary>
public class MenuBotones : MonoBehaviour
{
    public TMP_Text texto2Jugadores;
    public TMP_Text texto3Jugadores;
    public TMP_Text texto4Jugadores;

    public TMP_Text textoNormal;
    public TMP_Text textoRapido;

    // ------------------------------------------------------------------ Modo

    public void SeleccionarModoNormal()
    {
        SesionPartida.SeleccionarModo(ModoPartida.Normal);
        MostrarModo(ModoPartida.Normal);
    }

    public void SeleccionarModoRapido()
    {
        SesionPartida.SeleccionarModo(ModoPartida.Rapido);
        MostrarModo(ModoPartida.Rapido);
    }

    private void MostrarModo(ModoPartida elegido)
    {
        textoNormal.text = elegido == ModoPartida.Normal ? "NORMAL SELECCIONADO" : "NORMAL";
        textoRapido.text = elegido == ModoPartida.Rapido ? "RÁPIDO SELECCIONADO" : "RÁPIDO";
    }

    // ----------------------------------------------------- Cantidad de jugadores

    public void Seleccionar2Jugadores() { SeleccionarCantidad(2); }
    public void Seleccionar3Jugadores() { SeleccionarCantidad(3); }
    public void Seleccionar4Jugadores() { SeleccionarCantidad(4); }

    private void SeleccionarCantidad(int cantidad)
    {
        SesionPartida.SeleccionarCantidadJugadores(cantidad);

        MostrarCantidad(texto2Jugadores, 2, cantidad);
        MostrarCantidad(texto3Jugadores, 3, cantidad);
        MostrarCantidad(texto4Jugadores, 4, cantidad);
    }

    private static void MostrarCantidad(TMP_Text texto, int cantidadDelBoton, int elegida)
    {
        texto.text = cantidadDelBoton == elegida
            ? $"{cantidadDelBoton} JUGADORES SELECCIONADOS"
            : $"{cantidadDelBoton} JUGADORES";
    }

    // --------------------------------------------------------------- Escenas

    public void IniciarJuego() { SceneManager.LoadScene(NombresEscenas.Juego); }
    public void SalirDelJuego() { SceneManager.LoadScene(NombresEscenas.Menu); }
    public void AbrirConfiguracion() { SceneManager.LoadScene(NombresEscenas.Configuracion); }
    public void AbrirConfiguracionMultijugador() { SceneManager.LoadScene(NombresEscenas.LobbyMultijugador); }
    public void AbrirReglas() { SceneManager.LoadScene(NombresEscenas.Reglas); }
    public void ConectarMultijugador() { SceneManager.LoadScene(NombresEscenas.Lobby); }
    public void ConectarCreacionDeSalas() { SceneManager.LoadScene(NombresEscenas.Salas); }

    public void SalirDeLaAplicacion()
    {
        Application.Quit();
    }
}
