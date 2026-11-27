using UnityEngine;
using UnityEngine.InputSystem;

// Objetivo del segundo nivel: cerrar las válvulas de presión y alcanzar la escalera.
public sealed class SalaMaquinas : MonoBehaviour
{
    [SerializeField] private PlayerMotor jugador;
    [SerializeField] private SpriteRenderer[] valvulas;
    [SerializeField] private Transform ingeniero;
    private bool[] cerradas;
    private Quaternion[] giros;
    private PlayerRespawn reaparicion;
    private Camera camara;
    private bool puntoSeguro;
    private string aviso = "Cierra las dos válvulas y alcanza la escalera de emergencia.";
    private float avisoHasta;
    private GUIStyle titulo, texto, nube, panel;
    private Texture2D placa, cola;
    public int ValvulasCerradas { get; private set; }
    public bool PuedeSalir => ValvulasCerradas == valvulas.Length;

    private void Awake()
    {
        camara = GetComponent<Camera>();
        reaparicion = jugador.GetComponent<PlayerRespawn>();
        cerradas = new bool[valvulas.Length];
        giros = new Quaternion[valvulas.Length];
        for (int i = 0; i < valvulas.Length; i++) giros[i] = valvulas[i].transform.rotation;
        avisoHasta = Time.time + 7f;
    }

    private void Update()
    {
        if (!jugador.enabled || TitanicMenu.Pausado) return;
        Vector2 p = jugador.transform.position;
        if (!puntoSeguro && p.x >= 31.25f)
        {
            puntoSeguro = true;
            TitanicAudio.Reproducir(TitanicAudio.Efecto.PuntoSeguro);
            reaparicion.FijarPuntoSeguro(new Vector3(31.25f, 0.495f, 0));
            Avisar("Punto seguro: sala de calderas.");
        }
        for (int i = 0; i < valvulas.Length; i++)
        {
            if (cerradas[i] || Vector2.Distance(p, valvulas[i].transform.position) > 1.25f) continue;
            if (Keyboard.current?.eKey.wasPressedThisFrame == true || TitanicVoz.Interactuar) CerrarValvula(i);
        }
        if (p.x > 57f && !PuedeSalir && Time.time > avisoHasta)
            Avisar("La salida sigue bloqueada: cierra las dos válvulas.");
    }

    public void CerrarValvula(int indice)
    {
        if (indice < 0 || indice >= cerradas.Length || cerradas[indice] || !jugador.enabled) return;
        if (Vector2.Distance(jugador.transform.position, valvulas[indice].transform.position) > 1.25f) return;
        cerradas[indice] = true;
        ValvulasCerradas++;
        valvulas[indice].color = new Color32(140, 245, 190, 255);
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Valvula);
        Avisar(PuedeSalir ? "¡Paso despejado! Alcanza la escalera de la derecha." : "Primera válvula cerrada. Busca la segunda.");
    }

    private void Avisar(string mensaje) { aviso = mensaje; avisoHasta = Time.time + 4.5f; }

    public void Reiniciar()
    {
        ValvulasCerradas = 0;
        puntoSeguro = false;
        for (int i = 0; i < valvulas.Length; i++)
        {
            cerradas[i] = false;
            valvulas[i].color = Color.white;
            valvulas[i].transform.rotation = giros[i];
        }
        Avisar("Cierra las dos válvulas y alcanza la escalera de emergencia.");
    }

    private void OnGUI()
    {
        if (titulo == null)
        {
            placa = new Texture2D(24,24,TextureFormat.RGBA32,false);
            cola = new Texture2D(20,13,TextureFormat.RGBA32,false);
            Color oscuro = new Color32(19,31,43,249), borde = new Color32(207,157,91,255);
            for (int y=0;y<24;y++) for(int x=0;x<24;x++)
            {
                float dx=x-Mathf.Clamp(x,6,17), dy=y-Mathf.Clamp(y,6,17), d=dx*dx+dy*dy;
                placa.SetPixel(x,y,d>36?Color.clear:d>24?borde:oscuro);
            }
            for (int y=0;y<13;y++) for(int x=0;x<20;x++)
            {
                float limite=y*.74f, d=Mathf.Abs(x-9.5f);
                cola.SetPixel(x,y,d>limite?Color.clear:d>limite-1.3f?borde:oscuro);
            }
            placa.Apply(); cola.Apply();
            panel=new GUIStyle { border=new RectOffset(8,8,8,8) };
            panel.normal.background=placa;
            titulo = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            titulo.normal.textColor = new Color32(255, 216, 156, 255);
            texto = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            texto.normal.textColor = Color.white;
            nube = new GUIStyle(panel) { fontSize = 16, wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(12,12,8,8) };
            nube.normal.textColor = Color.white;
        }
        float escala = Mathf.Max(0.1f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
        Matrix4x4 anterior = GUI.matrix;
        GUI.matrix *= Matrix4x4.Scale(new Vector3(escala, escala, 1));
        try
        {
            float w = Screen.width / escala, h = Screen.height / escala;
            GUI.Label(new Rect(14,14,365,76), GUIContent.none,panel);
            GUI.Label(new Rect(27,20,344,25), "NIVEL 2 · CALDERAS DEL TITANIC", titulo);
            GUI.Label(new Rect(27,48,344,26), $"VÁLVULAS  {ValvulasCerradas}/{valvulas.Length}     E o «interactúa»", texto);
            if (!jugador.enabled) return;
            if (Time.time < avisoHasta) GUI.Box(new Rect(w/2-290,h-68,580,48), aviso,nube);
            for (int i = 0; i < valvulas.Length; i++)
                if (Vector2.Distance(jugador.transform.position,valvulas[i].transform.position) < 2.1f)
                    Burbuja(valvulas[i].transform.position + Vector3.up*0.7f,
                        cerradas[i] ? "Válvula cerrada" : "Cierra la válvula con E o «interactúa»", 248,w,h);
            if (ingeniero != null && Mathf.Abs(jugador.transform.position.x-ingeniero.position.x) < 3f)
                Burbuja(ingeniero.position+Vector3.up*0.85f,
                    "¡La presión está subiendo!\nCierra las dos válvulas para abrir la salida.",300,w,h);
        }
        finally { GUI.matrix = anterior; }
    }

    private void Burbuja(Vector3 mundo, string mensaje, float ancho, float w, float h)
    {
        Vector3 v = camara.WorldToViewportPoint(mundo);
        if (v.z <= 0 || v.x < 0 || v.x > 1) return;
        float x=Mathf.Clamp(v.x*w-ancho/2,12,w-ancho-12), y=Mathf.Clamp((1-v.y)*h-72,100,h-144);
        GUI.DrawTexture(new Rect(Mathf.Clamp(v.x*w,x+15,x+ancho-15)-10,y+58,20,13),cola);
        GUI.Label(new Rect(x,y,ancho,60),mensaje,nube);
    }

    private void OnDestroy() { if(placa!=null)Destroy(placa); if(cola!=null)Destroy(cola); }
}
