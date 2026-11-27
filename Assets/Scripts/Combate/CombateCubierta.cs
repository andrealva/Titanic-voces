using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class CombateCubierta : MonoBehaviour
{
    [SerializeField] private PlayerMotor jugador;
    [SerializeField] private SpriteRenderer pistolaRecogible;
    [SerializeField] private SpriteRenderer pistolaEnMano;
    [SerializeField] private Sprite proyectil;
    [SerializeField] private SaqueadorCubierta[] saqueadores;

    private sealed class Disparo
    {
        public SpriteRenderer imagen;
        public Vector2 direccion;
        public bool delJugador;
        public bool avisoCercano;
        public float caduca;
    }

    private readonly List<Disparo> disparos = new List<Disparo>();
    private readonly RaycastHit2D[] impactos = new RaycastHit2D[24];
    private PlayerRespawn reaparicion;
    private SpriteRenderer personaje;
    private Collider2D cuerpo;
    private GUIStyle estado;
    private GUIStyle detalle;
    private GUIStyle alerta;
    private GUIStyle fondo;
    private bool armada;
    private bool reiniciandoNivel;
    private int salud = 3;
    private float inmuneHasta;
    private float proximoDisparo;

    public bool TienePistola => armada;
    public int Salud => salud;
    public PlayerMotor Jugador => jugador;
    public bool Activo => !reiniciandoNivel && jugador != null && jugador.enabled;

    private void Awake()
    {
        reaparicion = jugador.GetComponent<PlayerRespawn>();
        personaje = jugador.GetComponentInChildren<SpriteRenderer>();
        cuerpo = jugador.GetComponent<Collider2D>();
        foreach (SaqueadorCubierta saqueador in saqueadores)
            saqueador.Conectar(this);
    }

    private void OnEnable()
    {
        if (reaparicion != null) reaparicion.Reaparecido += AlReaparecer;
    }

    private void OnDisable()
    {
        if (reaparicion != null) reaparicion.Reaparecido -= AlReaparecer;
        LimpiarDisparos();
        if (personaje != null) personaje.color = Color.white;
    }

    private void Update()
    {
        if (TitanicMenu.Pausado) return;
        if (!Activo)
        {
            LimpiarDisparos();
            personaje.color = Color.white;
            return;
        }
        if (!armada && Vector2.Distance(jugador.transform.position, pistolaRecogible.transform.position) < 0.85f)
        {
            armada = true;
            pistolaRecogible.enabled = false;
            pistolaEnMano.enabled = true;
            TitanicAudio.Reproducir(TitanicAudio.Efecto.RecogerPistola);
        }
        float direccion = personaje.flipX ? -1 : 1;
        pistolaEnMano.transform.position = jugador.transform.position + new Vector3(direccion * 0.29f, 0.13f, 0);
        pistolaEnMano.flipX = direccion < 0;
        personaje.color = Time.time < inmuneHasta && Mathf.FloorToInt(Time.time * 12f) % 2 == 0
            ? new Color(1, 0.55f, 0.45f, 0.6f) : Color.white;

        if (Keyboard.current?.jKey.isPressed == true || TitanicVoz.Disparar)
            DispararJugador();
        ActualizarDisparos();
    }

    public void DispararJugador()
    {
        if (!Activo || !armada || Time.time < proximoDisparo) return;
        float direccion = personaje.flipX ? -1 : 1;
        Lanzar((Vector2)jugador.transform.position + new Vector2(direccion * 0.37f, 0.13f),
            direccion, true);
        proximoDisparo = Time.time + 0.3f;
    }

    public void Lanzar(Vector2 origen, float direccion, bool delJugador)
    {
        if (!Activo || disparos.Count >= 40) return;
        var go = new GameObject(delJugador ? "Disparo del tripulante" : "Disparo del saqueador");
        go.transform.position = origen;
        var imagen = go.AddComponent<SpriteRenderer>();
        imagen.sprite = proyectil;
        imagen.sortingOrder = 5;
        imagen.flipX = direccion < 0;
        imagen.color = delJugador ? new Color(0.6f, 1f, 1f) : new Color(1f, 0.6f, 0.3f);
        disparos.Add(new Disparo
        {
            imagen = imagen,
            direccion = Vector2.right * direccion * (delJugador ? 12f : 5.2f),
            delJugador = delJugador,
            caduca = Time.time + 3.5f
        });
        TitanicAudio.Reproducir(delJugador ? TitanicAudio.Efecto.DisparoJugador : TitanicAudio.Efecto.DisparoEnemigo,
            delJugador ? 1f : VolumenCercano(origen.x));
    }

    private float VolumenCercano(float x) => Mathf.Lerp(0.95f, 0.34f,
        Mathf.InverseLerp(1f, 10f, Mathf.Abs(x - jugador.transform.position.x)));

    private void ActualizarDisparos()
    {
        var filtro = new ContactFilter2D { useTriggers = true };
        for (int i = disparos.Count - 1; i >= 0; i--)
        {
            Disparo bala = disparos[i];
            Vector2 origen = bala.imagen.transform.position;
            Vector2 paso = bala.direccion * Time.deltaTime;
            int cantidad = Physics2D.Raycast(origen, paso.normalized, filtro, impactos, paso.magnitude);
            bool consumida = Time.time > bala.caduca;
            for (int k = 0; k < cantidad && !consumida; k++)
            {
                Collider2D otro = impactos[k].collider;
                var enemigo = otro.GetComponentInParent<SaqueadorCubierta>();
                if (bala.delJugador && enemigo != null && enemigo.Vivo)
                {
                    enemigo.RecibirImpacto();
                    consumida = true;
                }
                else if (!bala.delJugador && otro == cuerpo)
                {
                    RecibirImpacto();
                    // Reaparecer o perder el nivel limpia la lista de proyectiles.
                    if (disparos.Count == 0) return;
                    consumida = true;
                }
                else if (!otro.isTrigger && otro != cuerpo && enemigo == null)
                {
                    TitanicAudio.Reproducir(TitanicAudio.Efecto.Rebote, VolumenCercano(impactos[k].point.x) * 0.55f);
                    consumida = true;
                }
            }
            if (consumida)
            {
                Destroy(bala.imagen.gameObject);
                disparos.RemoveAt(i);
            }
            else
            {
                Vector2 destino = origen + paso;
                Vector2 centro = cuerpo.bounds.center;
                if (!bala.delJugador && !bala.avisoCercano && (origen.x - centro.x) * (destino.x - centro.x) <= 0f
                    && Mathf.Abs(destino.y - centro.y) < 1.65f)
                {
                    bala.avisoCercano = true;
                    TitanicAudio.Reproducir(TitanicAudio.Efecto.BalaCerca, 0.65f);
                }
                bala.imagen.transform.position = destino;
            }
        }
    }

    public void RecibirImpacto()
    {
        if (!Activo || Time.time < inmuneHasta) return;
        salud--;
        inmuneHasta = Time.time + 1.2f;
        TitanicAudio.Reproducir(TitanicAudio.Efecto.HeridaJugador);
        if (salud <= 0) PerderNivel();
    }

    private void PerderNivel()
    {
        // La derrota reinicia toda la escena, incluidos objetivos y punto seguro.
        reiniciandoNivel = true;
        TitanicAudio.Reproducir(TitanicAudio.Efecto.Derrota, 0.85f);
        jugador.enabled = false;
        cuerpo.attachedRigidbody.linearVelocity = Vector2.zero;
        LimpiarDisparos();
        SceneManager.LoadScene(gameObject.scene.path);
    }

    private void AlReaparecer()
    {
        salud = 3;
        inmuneHasta = Time.time + 1.6f;
        LimpiarDisparos();
        foreach (SaqueadorCubierta saqueador in saqueadores) saqueador.CancelarDisparo();
    }

    public void Reiniciar()
    {
        reiniciandoNivel = false;
        AlReaparecer();
        armada = false;
        proximoDisparo = 0;
        pistolaEnMano.enabled = false;
        pistolaRecogible.enabled = true;
        foreach (SaqueadorCubierta saqueador in saqueadores) saqueador.Reiniciar();
    }

    private void LimpiarDisparos()
    {
        foreach (Disparo bala in disparos)
            if (bala.imagen != null) Destroy(bala.imagen.gameObject);
        disparos.Clear();
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (estado == null)
        {
            estado = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            estado.normal.textColor = new Color32(255, 212, 144, 255);
            detalle = new GUIStyle(estado) { fontSize = 15, fontStyle = FontStyle.Normal };
            detalle.normal.textColor = Color.white;
            fondo = new GUIStyle(GUI.skin.box);
            alerta = new GUIStyle(estado) { alignment = TextAnchor.MiddleCenter };
        }
        float escala = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        Matrix4x4 anterior = GUI.matrix;
        GUI.matrix = anterior * Matrix4x4.Scale(new Vector3(escala, escala, 1));
        try
        {
            float ancho = Screen.width / escala;
            GUI.Box(new Rect(ancho - 298, 14, 282, 62), GUIContent.none, fondo);
            GUI.Label(new Rect(ancho - 285, 20, 260, 23), $"VIDAS   {salud}/3", estado);
            GUI.Label(new Rect(ancho - 285, 45, 260, 24),
                armada ? "J disparar    ESPACIO esquivar" : "Recoge la pistola junto al inicio", detalle);
            if (!Activo) return;
            var camara = GetComponent<Camera>();
            foreach (SaqueadorCubierta saqueador in saqueadores)
            {
                if (!saqueador.Apuntando) continue;
                Vector3 p = camara.WorldToViewportPoint(saqueador.transform.position + Vector3.up * 0.72f);
                if (p.z <= 0 || p.x < 0 || p.x > 1) continue;
                var rect = new Rect(p.x * ancho - 75, (1 - p.y) * Screen.height / escala - 24, 150, 30);
                GUI.Box(rect, GUIContent.none, fondo);
                GUI.Label(rect, "¡VA A DISPARAR!", alerta);
            }
        }
        finally { GUI.matrix = anterior; }
    }
}
