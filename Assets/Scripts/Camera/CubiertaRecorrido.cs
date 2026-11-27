using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Camera))]
public class CubiertaRecorrido : MonoBehaviour
{
    [SerializeField] private PlayerMotor jugador;
    [SerializeField] private Vector2 limitesX = new Vector2(0f, 61.44f);
    [SerializeField] private float metaX = 59.8f;

    [SerializeField] private string siguienteEscena = "";
    [SerializeField] private string mensajeMeta = "Llegaste a la luz de rescate";
    private SalaMaquinas salaMaquinas;
    private Camera camara;
    private CubiertaRescate rescate;
    private CombateCubierta combate;
    private Rigidbody2D cuerpo;
    private PlayerRespawn reaparicion;
    private SpriteRenderer personaje;
    private Sprite reposo;
    private float alturaInicial;
    private bool llego;

    private void Awake()
    {
        camara = GetComponent<Camera>();
        TryGetComponent(out rescate);
        TryGetComponent(out combate);
        TryGetComponent(out salaMaquinas);
        alturaInicial = camara.orthographicSize;
        cuerpo = jugador.GetComponent<Rigidbody2D>();
        reaparicion = jugador.GetComponent<PlayerRespawn>();
        personaje = jugador.GetComponentInChildren<SpriteRenderer>();
        reposo = personaje.sprite;
    }

    private void LateUpdate()
    {
        if (TitanicMenu.Pausado) return;
        camara.orthographicSize = Mathf.Min(alturaInicial, (limitesX.y - limitesX.x) * 0.5f / camara.aspect);
        float mitadAncho = camara.orthographicSize * camara.aspect;
        Vector3 posicion = transform.position;
        posicion.x = Mathf.Clamp(jugador.transform.position.x + 1.5f,
            limitesX.x + mitadAncho, limitesX.y - mitadAncho);
        transform.position = posicion;

        if (!jugador.enabled || llego || cuerpo.position.x < metaX || (rescate != null && !rescate.PuedeSalir) || (salaMaquinas != null && !salaMaquinas.PuedeSalir)) return;

        llego = true;
        cuerpo.linearVelocity = Vector2.zero;
        jugador.enabled = false;
        personaje.sprite = reposo;

        // Una escena siguiente convierte la meta en un paso automático al otro nivel.
        bool haySiguiente = !string.IsNullOrEmpty(siguienteEscena);
        TitanicAudio.Reproducir(haySiguiente ? TitanicAudio.Efecto.NivelCompleto : TitanicAudio.Efecto.JuegoCompleto);
        if (haySiguiente)
            SceneManager.LoadScene(siguienteEscena);
    }

    private void OnGUI()
    {
        if (TitanicMenu.Pausado || !llego || !string.IsNullOrEmpty(siguienteEscena)) return;

        float ancho = Mathf.Min(360f, Screen.width - 24f);
        var tarjeta = new Rect((Screen.width - ancho) * 0.5f, Screen.height * 0.42f, ancho, 105f);
        GUI.Box(tarjeta, mensajeMeta);
        if (GUI.Button(new Rect(tarjeta.x + 20f, tarjeta.y + 47f, ancho - 40f, 36f), "Volver a jugar"))
        {
            TitanicAudio.Reproducir(TitanicAudio.Efecto.Menu, 0.65f);
            rescate?.Reiniciar();
            salaMaquinas?.Reiniciar();
            reaparicion.ReiniciarDesdeInicio();
            combate?.Reiniciar();
            jugador.enabled = true;
            llego = false;
        }
    }
}
