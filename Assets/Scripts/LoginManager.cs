using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Autenticación: Unity Authentication (usuario + contraseña).
// Persistencia: Unity Cloud Save con datos del jugador en la nube, clave-valor.

public class LoginManager : MonoBehaviour
{
    [Header("Campos de texto")]
    [SerializeField] private TMP_InputField inputUsuario;
    [SerializeField] private TMP_InputField inputContrasena;

    [Header("Textos")]
    [SerializeField] private TMP_Text textoMensaje;
    [SerializeField] private TMP_Text textoDatos;

    [Header("Botones")]
    [SerializeField] private Button botonRegistrar;
    [SerializeField] private Button botonLogin;
    [SerializeField] private Button botonJugar;
    [SerializeField] private Button botonCerrarSesion;

    [Header("Escena del juego")]
    [SerializeField] private string escenaJuego = "MainScene";

    // Claves que usamos en Cloud Save
    private const string CLAVE_FECHA_REGISTRO = "fechaRegistro";
    private const string CLAVE_NUM_ACCESOS = "numeroAccesos";
    private const string CLAVE_ULTIMO_ACCESO = "ultimoAcceso";
    private const string CLAVE_MEJOR_PUNTUACION = "mejorPuntuacion";

    private async void Start()
    {
        botonJugar.interactable = false;
        botonCerrarSesion.interactable = false;
        textoDatos.text = "";
        MostrarMensaje("Conectando con los servicios de Unity...", Color.white);

        try
        {
            // Inicializar los servicios de Unity
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            // Si quedaba una sesión abierta de antes, la cerramos para obligar a hacer login
            if (AuthenticationService.Instance.IsSignedIn)
                AuthenticationService.Instance.SignOut(true);

            MostrarMensaje("Introduce tu usuario y contraseña.", Color.white);
        }
        catch (Exception e)
        {
            MostrarMensaje("No se pudo conectar con los servicios de Unity. Comprueba tu conexión.", Color.red);
            Debug.LogException(e);
        }
    }

    public async void Registrar()
    {
        string usuario = inputUsuario.text.Trim();
        string contrasena = inputContrasena.text;

        if (!ValidarCampos(usuario, contrasena)) return;

        BloquearBotones(true);
        MostrarMensaje("Creando cuenta...", Color.white);

        try
        {
            // Crea la cuenta en Unity Authentication
            await AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(usuario, contrasena);

            // Datos iniciales del jugador en Cloud Save
            var datosIniciales = new Dictionary<string, object>
            {
                { CLAVE_FECHA_REGISTRO, DateTime.Now.ToString("dd/MM/yyyy HH:mm") },
                { CLAVE_NUM_ACCESOS, 1 },
                { CLAVE_ULTIMO_ACCESO, DateTime.Now.ToString("dd/MM/yyyy HH:mm") },
                { CLAVE_MEJOR_PUNTUACION, 0 }
            };
            await CloudSaveService.Instance.Data.Player.SaveAsync(datosIniciales);

            MostrarMensaje("¡Cuenta creada! Sesión iniciada como " + usuario, Color.green);
            await CargarYMostrarDatos(usuario);
            SesionIniciada();
        }
        catch (AuthenticationException e)
        {
            MostrarMensaje(TraducirError(e), Color.red);
            Debug.LogException(e);
            BloquearBotones(false);
        }
        catch (RequestFailedException e)
        {
            MostrarMensaje(TraducirError(e), Color.red);
            Debug.LogException(e);
            BloquearBotones(false);
        }
    }

    public async void IniciarSesion()
    {
        string usuario = inputUsuario.text.Trim();
        string contrasena = inputContrasena.text;

        if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(contrasena))
        {
            MostrarMensaje("Rellena usuario y contraseña.", Color.yellow);
            return;
        }

        BloquearBotones(true);
        MostrarMensaje("Iniciando sesión...", Color.white);

        try
        {
            await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(usuario, contrasena);

            // Cargamos los datos guardados y actualizamos los accesos
            await CargarYMostrarDatos(usuario, sumarAcceso: true);

            MostrarMensaje("¡Bienvenido de nuevo, " + usuario + "!", Color.green);
            SesionIniciada();
        }
        catch (RequestFailedException e)
        {
            // Al iniciar sesión, cualquier error que no sea de conexión significa credenciales incorrectas
            MostrarMensaje(EsErrorDeConexion(e)
                ? "No hay conexión con el servidor. Comprueba tu conexión."
                : "Usuario o contraseña incorrectos.", Color.red);
            Debug.LogException(e);
            BloquearBotones(false);
        }
    }

    private async Task CargarYMostrarDatos(string usuario, bool sumarAcceso = false)
    {
        var claves = new HashSet<string>
        {
            CLAVE_FECHA_REGISTRO, CLAVE_NUM_ACCESOS, CLAVE_ULTIMO_ACCESO, CLAVE_MEJOR_PUNTUACION
        };

        var datos = await CloudSaveService.Instance.Data.Player.LoadAsync(claves);

        string fechaRegistro = datos.TryGetValue(CLAVE_FECHA_REGISTRO, out var f) ? f.Value.GetAs<string>() : "-";
        int numAccesos = datos.TryGetValue(CLAVE_NUM_ACCESOS, out var n) ? n.Value.GetAs<int>() : 0;
        string ultimoAcceso = datos.TryGetValue(CLAVE_ULTIMO_ACCESO, out var u) ? u.Value.GetAs<string>() : "-";
        int mejorPuntuacion = datos.TryGetValue(CLAVE_MEJOR_PUNTUACION, out var p) ? p.Value.GetAs<int>() : 0;

        // Mostramos el último acceso
        textoDatos.text =
            "Usuario: " + usuario + "\n" +
            "Registrado el: " + fechaRegistro + "\n" +
            "Número de accesos: " + (sumarAcceso ? numAccesos + 1 : numAccesos) + "\n" +
            "Último acceso anterior: " + ultimoAcceso + "\n" +
            "Mejor puntuación: " + mejorPuntuacion;

        if (sumarAcceso)
        {
            numAccesos++;
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object>
            {
                { CLAVE_NUM_ACCESOS, numAccesos },
                { CLAVE_ULTIMO_ACCESO, DateTime.Now.ToString("dd/MM/yyyy HH:mm") }
            });
        }

        // Guardamos la sesión para poder usarla en otras escenas
        SesionJugador.NombreUsuario = usuario;
        SesionJugador.MejorPuntuacion = mejorPuntuacion;
    }

    public void Jugar()
    {
        SceneManager.LoadScene(escenaJuego);
    }

    public void CerrarSesion()
    {
        AuthenticationService.Instance.SignOut(true);
        SesionJugador.Limpiar();
        textoDatos.text = "";
        inputContrasena.text = "";
        botonJugar.interactable = false;
        botonCerrarSesion.interactable = false;
        BloquearBotones(false);
        MostrarMensaje("Sesión cerrada.", Color.white);
    }

    private bool ValidarCampos(string usuario, string contrasena)
    {
        if (usuario.Length < 3 || usuario.Length > 20)
        {
            MostrarMensaje("El usuario debe tener entre 3 y 20 caracteres.", Color.yellow);
            return false;
        }
        if (contrasena.Length < 8 || contrasena.Length > 30)
        {
            MostrarMensaje("La contraseña debe tener entre 8 y 30 caracteres, con mayúscula, minúscula, número y símbolo.", Color.yellow);
            return false;
        }
        return true;
    }

    private bool EsErrorDeConexion(RequestFailedException e)
    {
        string msg = e.Message.ToLower();
        return e.ErrorCode == CommonErrorCodes.TransportError
            || msg.Contains("network") || msg.Contains("connect") || msg.Contains("timeout");
    }

    private string TraducirError(RequestFailedException e)
    {
        if (EsErrorDeConexion(e))
            return "No hay conexión con el servidor. Revisa tu Internet.";

        string msg = e.Message.ToLower();
        if (msg.Contains("username") && msg.Contains("exist"))
            return "Ese nombre de usuario ya existe.";
        if (msg.Contains("password") && (msg.Contains("requirement") || msg.Contains("invalid") || msg.Contains("must")))
            return "La contraseña necesita 8-30 caracteres, mayúscula, minúscula, número y símbolo.";
        if (msg.Contains("username") && msg.Contains("invalid"))
            return "Usuario no válido (3-20 caracteres: letras, números, . - @ _).";
        if (msg.Contains("credentials") || msg.Contains("unauthorized") || msg.Contains("not found"))
            return "Usuario o contraseña incorrectos.";
        return "Error: " + e.Message;
    }

    private void SesionIniciada()
    {
        botonRegistrar.interactable = false;
        botonLogin.interactable = false;
        botonJugar.interactable = true;
        botonCerrarSesion.interactable = true;
    }

    private void BloquearBotones(bool bloquear)
    {
        botonRegistrar.interactable = !bloquear;
        botonLogin.interactable = !bloquear;
    }

    private void MostrarMensaje(string texto, Color color)
    {
        textoMensaje.text = texto;
        textoMensaje.color = color;
    }
}