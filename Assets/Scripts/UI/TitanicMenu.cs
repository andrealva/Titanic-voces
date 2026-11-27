using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-250)]
public sealed class TitanicMenu : MonoBehaviour
{
    private const string Portada = "PortadaTitanic";
    private const string NivelUno = "CubiertaTitanic";
    private const string NivelDos = "SalaMaquinasTitanic";
    private const string Autor = "Andre Alvarado Lira";
    private static readonly Color Oro = new Color32(236, 188, 117, 255);
    private static readonly Color Marfil = new Color32(251, 238, 214, 255);
    private static readonly Color Bruma = new Color32(186, 205, 225, 255);
    private enum Pantalla { Ninguna, Pausa, Controles, ConfirmarSalida }

    private Texture2D ilustracion;
    private GUIStyle titulo, subtitulo, credito, nota, cuerpo, encabezado, primario, secundario;
    private Texture2D fondoBoton, focoBoton, fondoPrimario, focoPrimario, pulsado;
    private Pantalla pantalla;
    private bool esPortada;
    private bool esNivel;
    private bool cambiando;
    private float escalaAnterior = 1;
    public static bool Pausado { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Preparar()
    {
        Pausado = false;
        TitanicVoz.LimpiarOrdenes();
        var interfaz = new GameObject("Interfaz Titanic");
        DontDestroyOnLoad(interfaz);
        interfaz.AddComponent<TitanicAudio>();
        interfaz.AddComponent<TitanicMenu>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += AlCargar;
        ConfigurarEscena(SceneManager.GetActiveScene().name);
    }

    private void AlCargar(Scene escena, LoadSceneMode modo) => ConfigurarEscena(escena.name);

    private void ConfigurarEscena(string escena)
    {
        QuitarPausa();
        pantalla = Pantalla.Ninguna;
        esPortada = escena == Portada;
        esNivel = escena == NivelUno || escena == NivelDos;
        TitanicAudio.ElegirAmbiente(escena == NivelUno ? TitanicAudio.Efecto.AmbienteCubierta :
            escena == NivelDos ? TitanicAudio.Efecto.AmbienteMaquinas : (TitanicAudio.Efecto?)null);
        cambiando = false;
        TitanicVoz.LimpiarOrdenes();
        if (esPortada && ilustracion == null)
            ilustracion = Resources.Load<Texture2D>("Titanic/Portada");
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            if (esNivel && pantalla == Pantalla.Ninguna) AbrirPausa();
            else if (pantalla == Pantalla.Controles || pantalla == Pantalla.ConfirmarSalida) Regresar();
            else if (esNivel && pantalla == Pantalla.Pausa) Continuar();
        }
        TitanicVoz.LeerOrdenes(esNivel && !Pausado && !cambiando);
    }

    private void AbrirPausa()
    {
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Menu, 0.55f);
        escalaAnterior = Time.timeScale;
        Pausado = true;
        Time.timeScale = 0;
        TitanicVoz.LimpiarOrdenes();
        pantalla = Pantalla.Pausa;
    }

    private void QuitarPausa()
    {
        if (Pausado) Time.timeScale = escalaAnterior;
        Pausado = false;
    }

    private void Continuar()
    {
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Menu, 0.55f);
        TitanicVoz.LimpiarOrdenes();
        QuitarPausa();
        pantalla = Pantalla.Ninguna;
    }

    private void Regresar()
    {
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Menu, 0.55f);
        pantalla = esPortada ? Pantalla.Ninguna : Pantalla.Pausa;
    }

    private void MostrarControles()
    {
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Menu, 0.55f);
        pantalla = Pantalla.Controles;
    }

    private void Cargar(string escena)
    {
        if (cambiando) return;
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Menu, 0.75f);
        cambiando = true;
        TitanicVoz.LimpiarOrdenes();
        QuitarPausa();
        SceneManager.LoadScene(escena);
    }

    private void OnGUI()
    {
        if (!esPortada && !esNivel) return;
        if (titulo == null) CrearEstilos();

        int profundidad = GUI.depth;
        Matrix4x4 matriz = GUI.matrix;
        GUI.depth = -100;
        float escala = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (escala <= 0) { GUI.depth = profundidad; return; }
        GUI.matrix = matriz * Matrix4x4.Scale(new Vector3(escala, escala, 1));
        float ancho = Screen.width / escala, alto = Screen.height / escala;
        try
        {
            if (esPortada) DibujarPortada(ancho, alto);
            if (esNivel && pantalla == Pantalla.Ninguna) DibujarBarra(ancho, alto);
            if (pantalla != Pantalla.Ninguna) DibujarPanel(ancho, alto);
        }
        finally
        {
            GUI.matrix = matriz;
            GUI.depth = profundidad;
        }
    }

    private void DibujarPortada(float ancho, float alto)
    {
        var ventana = new Rect(0, 0, ancho, alto);
        Rellenar(ventana, new Color32(7, 16, 30, 255));
        if (ilustracion != null) GUI.DrawTexture(ventana, ilustracion, ScaleMode.ScaleAndCrop);

        float x = 64, y = Mathf.Max(0f, (alto - 720) / 2f);
        if (Screen.width < 1.48f * Screen.height)
            Rellenar(new Rect(40, y + 45, 530, 634), new Color32(8, 17, 30, 239));

        Rellenar(new Rect(x, y + 91, 38, 2), Oro);
        GUI.Label(new Rect(x + 53, y + 76, 400, 30), "ATLÁNTICO NORTE  /  1912", nota);
        GUI.Label(new Rect(x - 5, y + 118, 620, 130), "TITANIC", titulo);
        GUI.Label(new Rect(x, y + 237, 520, 58), "Voces de esperanza", subtitulo);
        GUI.Label(new Rect(x, y + 312, 470, 34), Autor, credito);
        Rellenar(new Rect(x, y + 369, 460, 1), new Color32(164, 128, 75, 195));

        // Los paneles cubren la portada e impiden usar sus botones mientras están abiertos.
        if (pantalla == Pantalla.Ninguna)
        {
            if (GUI.Button(new Rect(x, y + 397, 460, 62), "Jugar", primario)) Cargar(NivelUno);
            if (GUI.Button(new Rect(x, y + 471, 200, 49), "Controles", secundario)) MostrarControles();
            DibujarBotonVoz(new Rect(x + 212, y + 471, 248, 49));
        }
        GUI.Label(new Rect(x, y + 540, 470, 55), TitanicVoz.Mensaje, cuerpo);
    }

    private void DibujarBarra(float ancho, float alto)
    {
        var voz = new Rect(ancho - 236, alto - 58, 123, 40);
        if (TitanicVoz.EnWeb) DibujarBotonVoz(voz, true);
        if (GUI.Button(new Rect(ancho - 103, alto - 58, 85, 40), "Menú", secundario)) AbrirPausa();

        if (TitanicVoz.EnWeb && TitanicVoz.Estado != 0)
        {
            string mensaje = TitanicVoz.Estado == 2 && TitanicVoz.UltimaOrden != null
                ? "Última orden · " + TitanicVoz.UltimaOrden : TitanicVoz.Mensaje;
            if (TitanicVoz.Estado == 2 && TitanicVoz.Movimiento != 0f)
                mensaje += TitanicVoz.Movimiento > 0f ? "\nAvance → · Di «alto» para parar" : "\nAvance ← · Di «alto» para parar";
            float anchoMensaje = 360;
            Rect estado = new Rect(ancho - anchoMensaje - 18, alto - 115, anchoMensaje, 48);
            Rellenar(estado, new Color32(9, 21, 36, 231));
            GUI.Label(new Rect(estado.x + 11, estado.y + 2, estado.width - 22, estado.height - 4), mensaje, cuerpo);
        }
    }

    private void DibujarBotonVoz(Rect rect, bool corto = false)
    {
        bool activo = TitanicVoz.MicrofonoActivo;
        string etiqueta = corto ? (activo ? "Apagar voz" : "Activar voz") : (activo ? "Apagar micrófono" : "Activar micrófono");
        bool habilitado = GUI.enabled;
        GUI.enabled = habilitado && TitanicVoz.EnWeb;
        if (GUI.Button(rect, etiqueta, secundario)) TitanicVoz.AlternarMicrofono();
        GUI.enabled = habilitado;
    }

    private void DibujarPanel(float ancho, float alto)
    {
        Rellenar(new Rect(0, 0, ancho, alto), new Color32(3, 9, 17, 197));
        bool controles = pantalla == Pantalla.Controles;
        float w = controles ? 730f : 520f;
        float h = controles ? 570f : 388f;
        float x = (ancho - w) * 0.5f, y = (alto - h) * 0.5f;
        Rellenar(new Rect(x, y, w, h), new Color32(13, 25, 42, 255));
        Rellenar(new Rect(x, y, w, 3), Oro);
        x += 32;
        y += 23;
        if (controles)
        {
            DibujarControles(x, y, w - 64);
            return;
        }

        if (pantalla == Pantalla.ConfirmarSalida)
        {
            GUI.Label(new Rect(x, y, 454, 54), "¿Volver a la portada?", encabezado);
            GUI.Label(new Rect(x, y + 67, 425, 60), "Se perderá el progreso del intento actual.", cuerpo);
            if (GUI.Button(new Rect(x, y + 163, 456, 56), "Seguir jugando", primario)) Continuar();
            if (GUI.Button(new Rect(x, y + 231, 456, 50), "Volver a la portada", secundario)) Cargar(Portada);
            return;
        }

        GUI.Label(new Rect(x, y, 456, 54), "Juego en pausa", encabezado);
        if (GUI.Button(new Rect(x, y + 76, 456, 55), "Continuar", primario)) Continuar();
        if (GUI.Button(new Rect(x, y + 144, 220, 48), "Controles", secundario)) MostrarControles();
        DibujarBotonVoz(new Rect(x + 232, y + 144, 224, 48));
        GUI.Label(new Rect(x, y + 202, 456, 50), TitanicVoz.Mensaje, cuerpo);
        if (GUI.Button(new Rect(x, y + 266, 456, 48), "Volver a la portada", secundario)) pantalla = Pantalla.ConfirmarSalida;
    }

    private void DibujarControles(float x, float y, float w)
    {
        GUI.Label(new Rect(x, y, w, 56), "Controles", encabezado);
        GUI.Label(new Rect(x, y + 67, 218, 25), "ACCIÓN", nota);
        GUI.Label(new Rect(x + 226, y + 67, 205, 25), "TECLADO", nota);
        GUI.Label(new Rect(x + 438, y + 67, w - 438, 25), "VOZ", nota);
        Fila(x, y + 104, w, "Moverse", "A / D o flechas", "Izquierda / Derecha");
        Fila(x, y + 148, w, "Detenerse", "Soltar la tecla", "Alto");
        Fila(x, y + 192, w, "Saltar", "Espacio", "Salta");
        Fila(x, y + 236, w, "Interactuar", "E", "Interactúa");
        Fila(x, y + 280, w, "Disparar", "J", "Dispara");
        Fila(x, y + 324, w, "Pausa / menú", "Esc o botón Menú", "—");
        GUI.Label(new Rect(x, y + 373, w, 48), "Di «corre» para avanzar y «alto» para parar. Di «salta» al llegar a una caja o combina «salta a la derecha».", cuerpo);
        GUI.Label(new Rect(x, y + 421, w, 30), "E entrega chalecos y cierra válvulas. Para disparar, recoge primero la pistola.", cuerpo);
        if (GUI.Button(new Rect(x, y + 457, 175, 48), "Volver", secundario)) Regresar();
        string sonido = TitanicAudio.SonidoActivo ? "Silenciar sonido" : "Activar sonido";
        if (GUI.Button(new Rect(x + 188, y + 457, 212, 48), sonido, secundario)) TitanicAudio.AlternarSonido();
        DibujarBotonVoz(new Rect(x + w - 244, y + 457, 244, 48));
        GUI.Label(new Rect(x, y + 510, w, 32), TitanicVoz.Mensaje, cuerpo);
    }

    private void Fila(float x, float y, float w, string accion, string tecla, string orden)
    {
        Rellenar(new Rect(x, y, w, 1), new Color32(43, 64, 83, 255));
        GUI.Label(new Rect(x, y + 2, 222, 40), accion, credito);
        GUI.Label(new Rect(x + 226, y + 2, 205, 40), tecla, cuerpo);
        GUI.Label(new Rect(x + 438, y + 2, w - 438, 40), orden, cuerpo);
    }

    private void CrearEstilos()
    {
        titulo = Texto(112, Marfil, FontStyle.Bold);
        subtitulo = Texto(42, Oro, FontStyle.Normal);
        credito = Texto(21, Marfil, FontStyle.Bold);
        nota = Texto(15, Oro, FontStyle.Bold);
        cuerpo = Texto(18, Bruma, FontStyle.Normal);
        cuerpo.wordWrap = true;
        encabezado = Texto(36, Marfil, FontStyle.Bold);
        fondoBoton = Pixel(new Color32(21, 39, 59, 255));
        focoBoton = Pixel(new Color32(45, 70, 96, 255));
        fondoPrimario = Pixel(new Color32(232, 185, 113, 255));
        focoPrimario = Pixel(new Color32(255, 215, 153, 255));
        pulsado = Pixel(new Color32(165, 126, 73, 255));
        primario = Boton(24, new Color32(15, 24, 37, 255), fondoPrimario, focoPrimario);
        secundario = Boton(17, Marfil, fondoBoton, focoBoton);
    }

    private static GUIStyle Texto(int tamano, Color color, FontStyle peso)
    {
        var estilo = new GUIStyle(GUI.skin.label)
        {
            fontSize = tamano, fontStyle = peso, alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(), richText = false
        };
        estilo.normal.textColor = color;
        return estilo;
    }

    private GUIStyle Boton(int tamano, Color color, Texture2D reposo, Texture2D foco)
    {
        var estilo = new GUIStyle(GUI.skin.button)
        {
            fontSize = tamano, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(), padding = new RectOffset(), richText = false
        };
        estilo.normal.background = reposo;
        estilo.hover.background = estilo.focused.background = foco;
        estilo.active.background = pulsado;
        estilo.normal.textColor = estilo.hover.textColor = estilo.focused.textColor = estilo.active.textColor = color;
        return estilo;
    }

    private static Texture2D Pixel(Color color)
    {
        var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        pixel.SetPixel(0, 0, color);
        pixel.Apply();
        return pixel;
    }

    private static void Rellenar(Rect rect, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = anterior;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargar;
        QuitarPausa();
        foreach (var pixel in new[] { fondoBoton, focoBoton, fondoPrimario, focoPrimario, pulsado })
            if (pixel != null) Destroy(pixel);
    }
}
