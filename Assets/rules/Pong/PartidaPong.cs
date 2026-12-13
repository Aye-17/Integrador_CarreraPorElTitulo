using System;

/// <summary>
/// Una partida de Pong entre dos jugadores: posiciones, pelota, puntos y reglas.
/// C# puro: quien la use (el servidor) solo la hace avanzar y envia el estado.
/// </summary>
public class PartidaPong
{
    private const float LimitePaleta = 200f;
    private const float LimiteVerticalPelota = 245f;
    private const float LimiteHorizontalPelota = 520f;
    /// <summary>Distancia horizontal de cada paleta al centro (la UI la usa para dibujar).</summary>
    public const float PosicionXPaleta = 430f;
    private const float ToleranciaXPaleta = 30f;
    private const float MitadAlturaPaleta = 70f;
    private const float XRebotePaleta = 400f;

    private readonly ConfiguracionPong configuracion;
    private readonly Random azar = new Random();

    private float movimientoIzquierda;
    private float movimientoDerecha;
    private float direccionX;
    private float direccionY;

    public ulong ClientIdRetador { get; private set; }
    public ulong ClientIdRival { get; private set; }
    public ulong ClientIdGanador { get; private set; }
    public ulong[] Participantes { get; private set; }

    public bool RivalSeleccionado { get; private set; }
    public bool EnCurso { get; private set; }
    public bool Terminado { get; private set; }

    public float PosicionIzquierda { get; private set; }
    public float PosicionDerecha { get; private set; }
    public float PelotaX { get; private set; }
    public float PelotaY { get; private set; }
    public int PuntosIzquierda { get; private set; }
    public int PuntosDerecha { get; private set; }

    /// <summary>Lo usa quien envia el estado para no mandarlo en cada frame.</summary>
    public float TiempoDesdeEnvio { get; set; }

    public PartidaPong(ulong clientIdRetador, ulong[] participantes, ConfiguracionPong configuracion)
    {
        ClientIdRetador = clientIdRetador;
        Participantes = participantes;
        this.configuracion = configuracion;
    }

    public bool PuedeElegirRival(ulong solicitante, ulong rival)
    {
        return !RivalSeleccionado &&
               solicitante == ClientIdRetador &&
               rival != solicitante &&
               Array.IndexOf(Participantes, rival) >= 0;
    }

    public void IniciarConRival(ulong clientIdRival)
    {
        ClientIdRival = clientIdRival;
        RivalSeleccionado = true;
        EnCurso = true;

        PosicionIzquierda = 0f;
        PosicionDerecha = 0f;
        PelotaX = 0f;
        PelotaY = 0f;

        Orientar(azar.NextDouble() > 0.5 ? 1f : -1f, Rango(-0.6f, 0.6f));
    }

    public ResultadoControlPong AplicarControl(ulong clientId, float movimiento)
    {
        if (float.IsNaN(movimiento) || float.IsInfinity(movimiento))
        {
            return ResultadoControlPong.MovimientoInvalido;
        }

        movimiento = Limitar(movimiento, -1f, 1f);

        if (clientId == ClientIdRetador)
        {
            movimientoIzquierda = movimiento;
            return ResultadoControlPong.Aplicado;
        }

        if (clientId == ClientIdRival)
        {
            movimientoDerecha = movimiento;
            return ResultadoControlPong.Aplicado;
        }

        return ResultadoControlPong.NoParticipa;
    }

    public void Simular(float deltaTiempo)
    {
        MoverPaletas(deltaTiempo);
        MoverPelota(deltaTiempo);
        RebotarEnBordes();
        RebotarEnPaletas();
        ResolverPuntos();
    }

    private void MoverPaletas(float deltaTiempo)
    {
        PosicionIzquierda = Limitar(
            PosicionIzquierda + movimientoIzquierda * configuracion.VelocidadPaleta * deltaTiempo,
            -LimitePaleta,
            LimitePaleta);

        PosicionDerecha = Limitar(
            PosicionDerecha + movimientoDerecha * configuracion.VelocidadPaleta * deltaTiempo,
            -LimitePaleta,
            LimitePaleta);
    }

    private void MoverPelota(float deltaTiempo)
    {
        PelotaX += direccionX * configuracion.VelocidadPelota * deltaTiempo;
        PelotaY += direccionY * configuracion.VelocidadPelota * deltaTiempo;
    }

    private void RebotarEnBordes()
    {
        if (PelotaY >= LimiteVerticalPelota)
        {
            PelotaY = LimiteVerticalPelota;
            direccionY = -Math.Abs(direccionY);
        }
        else if (PelotaY <= -LimiteVerticalPelota)
        {
            PelotaY = -LimiteVerticalPelota;
            direccionY = Math.Abs(direccionY);
        }
    }

    private void RebotarEnPaletas()
    {
        if (direccionX < 0f &&
            Math.Abs(PelotaX + PosicionXPaleta) < ToleranciaXPaleta &&
            Math.Abs(PelotaY - PosicionIzquierda) < MitadAlturaPaleta)
        {
            PelotaX = -XRebotePaleta;
            Orientar(Math.Abs(direccionX), direccionY + Rango(-0.25f, 0.25f));
        }
        else if (direccionX > 0f &&
                 Math.Abs(PelotaX - PosicionXPaleta) < ToleranciaXPaleta &&
                 Math.Abs(PelotaY - PosicionDerecha) < MitadAlturaPaleta)
        {
            PelotaX = XRebotePaleta;
            Orientar(-Math.Abs(direccionX), direccionY + Rango(-0.25f, 0.25f));
        }
    }

    private void ResolverPuntos()
    {
        if (PelotaX < -LimiteHorizontalPelota)
        {
            PuntosDerecha++;

            if (PuntosDerecha >= configuracion.PuntosParaGanar)
            {
                Terminar(ClientIdRival);
                return;
            }

            ReiniciarPelota(-1f);
        }
        else if (PelotaX > LimiteHorizontalPelota)
        {
            PuntosIzquierda++;

            if (PuntosIzquierda >= configuracion.PuntosParaGanar)
            {
                Terminar(ClientIdRetador);
                return;
            }

            ReiniciarPelota(1f);
        }
    }

    private void Terminar(ulong clientIdGanador)
    {
        ClientIdGanador = clientIdGanador;
        Terminado = true;
    }

    private void ReiniciarPelota(float sentidoX)
    {
        PelotaX = 0f;
        PelotaY = 0f;
        Orientar(sentidoX, Rango(-0.6f, 0.6f));
    }

    /// <summary>Guarda la direccion normalizada (largo 1).</summary>
    private void Orientar(float x, float y)
    {
        float largo = (float)Math.Sqrt(x * x + y * y);

        if (largo > 1e-5f)
        {
            direccionX = x / largo;
            direccionY = y / largo;
        }
        else
        {
            direccionX = 0f;
            direccionY = 0f;
        }
    }

    private float Rango(float minimo, float maximo)
    {
        return minimo + (float)azar.NextDouble() * (maximo - minimo);
    }

    private static float Limitar(float valor, float minimo, float maximo)
    {
        return Math.Min(Math.Max(valor, minimo), maximo);
    }
}
