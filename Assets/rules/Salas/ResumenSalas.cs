using System.Text;

/// <summary>Texto con el listado de salas que se muestra en el lobby.</summary>
public static class ResumenSalas
{
    public const string SinSalas = "No hay salas creadas.";

    public static string Construir(GestorSalas gestorSalas)
    {
        if (gestorSalas == null || gestorSalas.Salas.Count == 0)
        {
            return SinSalas;
        }

        StringBuilder resumen = new StringBuilder();

        foreach (Sala sala in gestorSalas.Salas)
        {
            resumen.AppendLine(
                $"{sala.Id} | {sala.Nombre} | " +
                $"{sala.Jugadores.Count}/{sala.MaxJugadores} jugadores | " +
                $"{sala.Estado} | " +
                $"{sala.Espectadores.Count} espectadores");
        }

        return resumen.ToString();
    }
}
