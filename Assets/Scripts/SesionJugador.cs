// Guarda los datos del jugador conectado mientras el juego está abierto, para poder usarlos desde cualquier escena.

public static class SesionJugador
{
    public static string NombreUsuario;
    public static int MejorPuntuacion;

    public static bool HaySesion => !string.IsNullOrEmpty(NombreUsuario);

    public static void Limpiar()
    {
        NombreUsuario = null;
        MejorPuntuacion = 0;
    }
}
