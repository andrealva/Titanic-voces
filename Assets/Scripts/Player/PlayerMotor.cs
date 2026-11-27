// -----------------------------------------------------------------------------
// PlayerMotor.cs
// Controla el movimiento horizontal y el salto del jugador usando física 2D.
// Recibe órdenes de cualquier IPlayerInputProvider (teclado, voz, etc.).
// -----------------------------------------------------------------------------
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerMotor : MonoBehaviour
{
    // ── Parámetros ajustables ──────────────────────────────────────────────
    [Header("Movimiento")]
    [Tooltip("Velocidad horizontal máxima en unidades/segundo.")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private SpriteRenderer characterSprite;

    [Header("Salto")]
    [Tooltip("Altura aproximada del salto en unidades, desde el suelo hasta el punto más alto.")]
    [SerializeField, Min(0.1f)] private float jumpHeight = 1.8f;

    [Header("Animación del tripulante")]
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite jumpRiseFrame;
    [SerializeField] private Sprite jumpFallFrame;
    [SerializeField, Min(1f)] private float runFramesPerSecond = 12f;

    [Header("Detección de suelo")]
    [Tooltip("Capas que cuentan como suelo.")]
    [SerializeField] private LayerMask groundLayer;

    // ── Estado ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
    private int contactCount;
    private bool isGrounded;
    private Sprite idleFrame;
    private float runElapsed;
    private bool haPisadoSuelo;
    private bool alternarPaso;
    private float proximoPaso;

    /// <summary>
    /// Proveedor de entrada actual. Se puede cambiar en tiempo de ejecución
    /// para pasar de teclado a voz sin tocar este script.
    /// </summary>
    private IPlayerInputProvider inputProvider;

    // ── API pública ────────────────────────────────────────────────────────

    /// <summary>Registra (o reemplaza) el proveedor de entrada.</summary>
    public void SetInputProvider(IPlayerInputProvider provider)
    {
        inputProvider = provider;
    }

    public bool IsGrounded => isGrounded;

    // ── Ciclo de vida ──────────────────────────────────────────────────────

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (characterSprite != null) idleFrame = characterSprite.sprite;
        // Congelar rotación para que el personaje no gire al chocar.
        rb.freezeRotation = true;
    }

    private void Start()
    {
        // Si no se ha asignado proveedor, buscar uno en el mismo GameObject.
        if (inputProvider == null)
        {
            var provider = GetComponent<IPlayerInputProvider>();
            if (provider != null)
                inputProvider = provider;
        }
    }

    private void FixedUpdate()
    {
        bool estabaEnSuelo = isGrounded;
        contactCount = rb.GetContacts(contacts);
        CheckGround();
        ApplyMovement();
        SonarContactoConSuelo(estabaEnSuelo);
    }

    private void SonarContactoConSuelo(bool estabaEnSuelo)
    {
        if (!isGrounded) return;

        if (!estabaEnSuelo && haPisadoSuelo)
        {
            TitanicAudio.Reproducir(TitanicAudio.Efecto.Aterrizaje, 0.65f);
            proximoPaso = Time.time + 0.22f;
        }
        haPisadoSuelo = true;

        if (Mathf.Abs(rb.linearVelocity.x) < 0.1f || Time.time < proximoPaso) return;
        TitanicAudio.Reproducir(alternarPaso ? TitanicAudio.Efecto.Paso1 : TitanicAudio.Efecto.Paso2, 0.44f);
        alternarPaso = !alternarPaso;
        proximoPaso = Time.time + 0.29f;
    }

    private void Update()
    {
        if (TitanicMenu.Pausado) return;
        // El salto se solicita en Update (para no perder el frame de pulsación)
        // pero se aplica con física, así que lo mandamos aquí.
        HandleJump();
    }

    // ── Lógica interna ─────────────────────────────────────────────────────

    private void CheckGround()
    {
        isGrounded = false;
        if (rb.linearVelocity.y > 0.1f) return;

        for (int i = 0; i < contactCount; i++)
        {
            ContactPoint2D contact = contacts[i];
            if (contact.normal.y < 0.65f) continue;

            Collider2D surface = contact.collider.attachedRigidbody == rb
                ? contact.otherCollider
                : contact.collider;
            if ((groundLayer.value & (1 << surface.gameObject.layer)) != 0)
            {
                isGrounded = true;
                return;
            }
        }
    }


    private void ApplyMovement()
    {
        if (inputProvider == null) return;

        float horizontal = inputProvider.MoveHorizontal;
        if (characterSprite != null && !Mathf.Approximately(horizontal, 0f))
            characterSprite.flipX = horizontal < 0f;

        Vector2 velocity = rb.linearVelocity;
        velocity.x = horizontal * moveSpeed;

        // Si ya tocamos una pared, no empujarla en cada paso de física.
        // Así la fricción no puede sostener al jugador en el aire.
        for (int i = 0; i < contactCount; i++)
        {
            Vector2 normal = contacts[i].normal;
            if (Mathf.Abs(normal.x) > 0.9f && velocity.x * normal.x < 0f)
            {
                velocity.x = 0f;
                break;
            }
        }

        rb.linearVelocity = velocity;
    }

    private void HandleJump()
    {
        if (inputProvider == null) return;

        if (inputProvider.JumpRequested && isGrounded)
        {
            float gravity = -Physics2D.gravity.y * rb.gravityScale;
            if (gravity <= 0f) return;

            float takeoffSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, takeoffSpeed);
            TitanicAudio.Reproducir(TitanicAudio.Efecto.Salto, 0.85f);
            TitanicVoz.ConfirmarSalto();
            isGrounded = false;
        }
    }

    private void LateUpdate()
    {
        if (characterSprite == null) return;

        Vector2 velocity = rb.linearVelocity;
        if (!isGrounded)
        {
            runElapsed = 0f;
            Sprite airFrame = velocity.y > 0.1f ? jumpRiseFrame : jumpFallFrame;
            characterSprite.sprite = airFrame != null ? airFrame : idleFrame;
            return;
        }

        if (Mathf.Abs(velocity.x) < 0.1f || runFrames == null || runFrames.Length == 0)
        {
            runElapsed = 0f;
            characterSprite.sprite = idleFrame;
            return;
        }

        int index = Mathf.FloorToInt(runElapsed * runFramesPerSecond) % runFrames.Length;
        characterSprite.sprite = runFrames[index];
        runElapsed += Time.deltaTime;
    }

}
