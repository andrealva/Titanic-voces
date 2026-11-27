using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public sealed class CubiertaRescate : MonoBehaviour
{
    [Serializable]
    private sealed class Pasajero
    {
        public string nombre;
        public Transform persona;
        public Transform chaleco;
        public string pideAyuda;
        public string agradece;
        [HideInInspector] public bool recogido;
        [HideInInspector] public bool rescatado;
        [NonSerialized] public bool avisoSonoro;
    }

    [SerializeField] private PlayerMotor jugador;
    [SerializeField] private Pasajero[] pasajeros;
    [SerializeField] private Vector2 puntoSeguro = new Vector2(31.25f, 0.495f);
    [SerializeField] private float metaX = 59.8f;

    private Camera camara;
    private PlayerRespawn reaparicion;
    private Pasajero cerca;
    private bool activoPuntoSeguro;
    private float avisoHasta;
    private string aviso;
    private int rescatados;
    private GUIStyle panel;
    private GUIStyle nombre;
    private GUIStyle texto;
    private GUIStyle hud;
    private GUIStyle hudDetalle;
    private Texture2D placa;
    private Texture2D cola;

    public bool PuedeSalir => rescatados == pasajeros.Length;

    private void OnEnable()
    {
        camara = GetComponent<Camera>();
        reaparicion = jugador.GetComponent<PlayerRespawn>();
    }

    private void Update()
    {
        if (!jugador.enabled || TitanicMenu.Pausado) return;

        Vector3 posicion = jugador.transform.position;
        if (!activoPuntoSeguro && posicion.x >= puntoSeguro.x
            && jugador.IsGrounded && Mathf.Abs(posicion.y - puntoSeguro.y) < 0.2f)
        {
            reaparicion.FijarPuntoSeguro(new Vector3(puntoSeguro.x, puntoSeguro.y, posicion.z));
            activoPuntoSeguro = true;
            TitanicAudio.Reproducir(TitanicAudio.Efecto.PuntoSeguro);
            MostrarAviso("Punto de control alcanzado");
        }

        cerca = null;
        float distanciaCercana = 2.05f;
        foreach (Pasajero pasajero in pasajeros)
        {
            ActualizarChaleco(pasajero, posicion);
            Vector3 diferencia = pasajero.persona.position - posicion;
            float distancia = Mathf.Abs(diferencia.x);
            if (distancia < distanciaCercana && Mathf.Abs(diferencia.y) < 1.3f)
            {
                cerca = pasajero;
                distanciaCercana = distancia;
            }
        }

        if (cerca != null && !cerca.avisoSonoro && !cerca.rescatado)
        {
            cerca.avisoSonoro = true;
            TitanicAudio.Reproducir(TitanicAudio.Efecto.AvisoPasajero, 0.7f);
        }

        if (cerca != null && cerca.recogido && !cerca.rescatado
            && (Keyboard.current?.eKey.wasPressedThisFrame == true || TitanicVoz.Interactuar))
        {
            cerca.rescatado = true;
            rescatados++;
            TitanicAudio.Reproducir(TitanicAudio.Efecto.Rescate);
            MostrarAviso(PuedeSalir ? "Evacuación lista. Avanza a la luz de rescate." : cerca.nombre + " tiene su chaleco.");
        }
    }

    private void ActualizarChaleco(Pasajero pasajero, Vector3 posicionJugador)
    {
        if (pasajero.recogido) return;
        Vector3 diferencia = pasajero.chaleco.position - posicionJugador;
        if (Mathf.Abs(diferencia.x) < 0.63f && Mathf.Abs(diferencia.y) < 0.64f)
        {
            pasajero.recogido = true;
            pasajero.chaleco.gameObject.SetActive(false);
            TitanicAudio.Reproducir(TitanicAudio.Efecto.RecogerChaleco);
            MostrarAviso("Chaleco recogido. Regresa con " + pasajero.nombre + ".");
        }
    }

    private void MostrarAviso(string mensaje)
    {
        aviso = mensaje;
        avisoHasta = Time.time + 3.2f;
    }

    public void Reiniciar()
    {
        rescatados = 0;
        cerca = null;
        activoPuntoSeguro = false;
        avisoHasta = 0f;
        foreach (Pasajero pasajero in pasajeros)
        {
            pasajero.recogido = false;
            pasajero.rescatado = false;
            pasajero.avisoSonoro = false;
            pasajero.chaleco.gameObject.SetActive(true);
        }
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (panel == null) CrearEstilos();

        float escala = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float ancho = Screen.width / escala;
        float alto = Screen.height / escala;
        Matrix4x4 matriz = GUI.matrix;
        GUI.matrix = matriz * Matrix4x4.Scale(new Vector3(escala, escala, 1f));
        try
        {
            GUI.Label(new Rect(16, 14, 330, 58), GUIContent.none, panel);
            GUI.Label(new Rect(29, 20, 306, 23), $"EVACUACIÓN   {rescatados}/{pasajeros.Length}", hud);
            GUI.Label(new Rect(29, 43, 306, 23), "Recoge los chalecos y entrégalos con E", hudDetalle);

            if (jugador.enabled && cerca != null)
                DibujarDialogo(cerca, ancho, alto);

            string instruccion = null;
            if (jugador.enabled)
            {
                float x = jugador.transform.position.x;
                if (x >= metaX - 3f && !PuedeSalir)
                    instruccion = "Rescate pendiente. Regresa para ayudar a los pasajeros.";
                else if (avisoHasta > Time.time)
                    instruccion = aviso;
            }
            if (instruccion != null)
            {
                const float anchoAviso = 460f;
                var rect = new Rect((ancho - anchoAviso) * 0.5f, alto - 60f, anchoAviso, 39f);
                GUI.Label(rect, GUIContent.none, panel);
                GUI.Label(new Rect(rect.x + 14, rect.y + 10, rect.width - 28, 23), instruccion, hudDetalle);
            }
        }
        finally
        {
            GUI.matrix = matriz;
        }
    }

    private void DibujarDialogo(Pasajero pasajero, float ancho, float alto)
    {
        Vector3 ancla = camara.WorldToViewportPoint(pasajero.persona.position + Vector3.up * 0.69f);
        if (ancla.z <= 0 || ancla.x < 0 || ancla.x > 1) return;

        const float anchoGlobo = 278f;
        const float altoGlobo = 84f;
        float puntaX = ancla.x * ancho;
        float x = Mathf.Clamp(puntaX - anchoGlobo * 0.5f, 13f, ancho - anchoGlobo - 13f);
        float y = Mathf.Clamp((1f - ancla.y) * alto - altoGlobo - 12f, 80f, alto - altoGlobo - 22f);
        GUI.DrawTexture(new Rect(Mathf.Clamp(puntaX, x + 15, x + anchoGlobo - 15) - 10, y + altoGlobo - 2, 20, 13), cola);
        GUI.Label(new Rect(x, y, anchoGlobo, altoGlobo), GUIContent.none, panel);
        GUI.Label(new Rect(x + 13, y + 8, anchoGlobo - 26, 22), pasajero.nombre, nombre);
        string mensaje = pasajero.rescatado ? pasajero.agradece :
            pasajero.recogido ? "Pulsa E para entregarme el chaleco." : pasajero.pideAyuda;
        GUI.Label(new Rect(x + 13, y + 32, anchoGlobo - 26, 45), mensaje, texto);
    }

    private void CrearEstilos()
    {
        var fondo = new Color32(19, 31, 43, 249);
        var borde = new Color32(207, 157, 91, 255);
        placa = new Texture2D(24, 24, TextureFormat.RGBA32, false);
        cola = new Texture2D(20, 13, TextureFormat.RGBA32, false);
        for (int y = 0; y < placa.height; y++)
        for (int x = 0; x < placa.width; x++)
        {
            float dx = x - Mathf.Clamp(x, 6, 17);
            float dy = y - Mathf.Clamp(y, 6, 17);
            float distancia = dx * dx + dy * dy;
            placa.SetPixel(x, y, distancia > 36 ? Color.clear : distancia > 24 ? borde : fondo);
        }
        for (int y = 0; y < cola.height; y++)
        for (int x = 0; x < cola.width; x++)
        {
            float limite = y * 0.74f;
            float distancia = Mathf.Abs(x - 9.5f);
            cola.SetPixel(x, y, distancia > limite ? Color.clear : distancia > limite - 1.3f ? borde : fondo);
        }
        placa.Apply();
        cola.Apply();
        panel = new GUIStyle { border = new RectOffset(8, 8, 8, 8) };
        panel.normal.background = placa;
        nombre = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, padding = new RectOffset() };
        nombre.normal.textColor = new Color32(252, 193, 111, 255);
        texto = new GUIStyle(nombre) { fontSize = 17, fontStyle = FontStyle.Normal, wordWrap = true };
        texto.normal.textColor = new Color32(250, 243, 223, 255);
        hud = new GUIStyle(nombre) { fontSize = 17 };
        hudDetalle = new GUIStyle(texto) { fontSize = 15, wordWrap = false };
    }

    private void OnDestroy()
    {
        if (placa != null) Destroy(placa);
        if (cola != null) Destroy(cola);
    }
}
