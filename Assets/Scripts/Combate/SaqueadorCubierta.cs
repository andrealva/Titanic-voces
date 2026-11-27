using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class SaqueadorCubierta : MonoBehaviour
{
    [SerializeField] private Sprite apunta;
    [SerializeField] private Sprite dispara;
    [SerializeField, Min(1)] private int impactosNecesarios = 2;
    [SerializeField, Min(0.3f)] private float tiempoAviso = 0.65f;
    [SerializeField, Min(0.4f)] private float pausaEntreDisparos = 1.45f;
    private CombateCubierta combate;
    private SpriteRenderer imagen;
    private BoxCollider2D objetivo;
    private int resistencia = 2;
    private float puedeDisparar;
    private float dispararaEn;
    private float destelloHasta;
    private float impactoHasta;
    private float direccion = -1;
    public bool Vivo => resistencia > 0;
    public bool Apuntando => Vivo && dispararaEn > 0;

    public void Conectar(CombateCubierta controlador)
    {
        combate = controlador;
        resistencia = impactosNecesarios;
        imagen = GetComponent<SpriteRenderer>();
        objetivo = GetComponent<BoxCollider2D>();
        CancelarDisparo();
    }

    public void CancelarDisparo()
    {
        dispararaEn = 0;
        destelloHasta = 0;
        puedeDisparar = Time.time + 1.1f;
    }

    private void Update()
    {
        if (TitanicMenu.Pausado || combate == null || !Vivo) return;
        imagen.sprite = Time.time < destelloHasta ? dispara : apunta;
        imagen.color = Time.time < impactoHasta ? new Color(1f, 0.5f, 0.4f) : Color.white;
        if (!combate.Activo) { dispararaEn = 0; return; }

        Vector2 delta = combate.Jugador.transform.position - transform.position;
        if (Mathf.Abs(delta.x) > 7.5f) { dispararaEn = 0; return; }
        // La altura de tiro permanece fija para que saltar sea una evasión viable.
        if (dispararaEn > 0)
        {
            if (Time.time < dispararaEn) return;
            combate.Lanzar((Vector2)transform.position + new Vector2(direccion * 0.53f, 0.15f), direccion, false);
            dispararaEn = 0;
            destelloHasta = Time.time + 0.14f;
            puedeDisparar = Time.time + pausaEntreDisparos;
        }
        else if (Time.time >= puedeDisparar)
        {
            direccion = delta.x < 0 ? -1 : 1;
            imagen.flipX = direccion > 0;
            objetivo.offset = new Vector2(direccion > 0 ? -0.22f : 0.22f, -0.06f);
            dispararaEn = Time.time + tiempoAviso;
            TitanicAudio.Reproducir(TitanicAudio.Efecto.AvisoEnemigo, 0.65f);
        }
    }

    public void RecibirImpacto()
    {
        if (!Vivo) return;
        resistencia--;
        impactoHasta = Time.time + 0.13f;
        TitanicAudio.Reproducir(TitanicAudio.Efecto.ImpactoEnemigo);
        if (Vivo) return;
        imagen.enabled = false;
        objetivo.enabled = false;
        dispararaEn = 0;
    }

    public void Reiniciar()
    {
        resistencia = impactosNecesarios;
        imagen.enabled = true;
        imagen.color = Color.white;
        objetivo.enabled = true;
        CancelarDisparo();
    }
}
