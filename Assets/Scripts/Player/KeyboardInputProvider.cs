// -----------------------------------------------------------------------------
// KeyboardInputProvider.cs
// Proveedor de entrada por teclado que usa el New Input System.
// Lee las acciones "Move" y "Jump" del InputActionAsset del proyecto.
// -----------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lee el teclado (A/D, flechas, Espacio) a través del Input System
/// e implementa <see cref="IPlayerInputProvider"/> para alimentar al
/// <see cref="PlayerMotor"/>.
/// </summary>
public class KeyboardInputProvider : MonoBehaviour, IPlayerInputProvider
{
    [Header("Input Actions Asset")]
    [Tooltip("Arrastra aquí el InputActionAsset del proyecto (InputSystem_Actions).")]
    [SerializeField] private InputActionAsset inputActions;

    private InputAction moveAction;
    private InputAction jumpAction;

    private float moveHorizontal;
    private bool jumpRequested;

    // ── IPlayerInputProvider ───────────────────────────────────────────────
    public float MoveHorizontal => Mathf.Abs(moveHorizontal) > 0.01f ? moveHorizontal : TitanicVoz.Movimiento;
    public bool JumpRequested => jumpRequested || TitanicVoz.Saltar;

    // ── Ciclo de vida ──────────────────────────────────────────────────────

    private void OnEnable()
    {
        if (inputActions == null)
        {
            Debug.LogError("[KeyboardInputProvider] No se ha asignado un InputActionAsset.");
            return;
        }

        moveAction = inputActions.FindAction("Player/Move");
        jumpAction = inputActions.FindAction("Player/Jump");

        if (moveAction != null) moveAction.Enable();
        if (jumpAction != null) jumpAction.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
    }

    private void Update()
    {
        // Leer movimiento horizontal (el eje X del Vector2 de Move).
        if (moveAction != null)
        {
            Vector2 move = moveAction.ReadValue<Vector2>();
            moveHorizontal = move.x;
            if (Mathf.Abs(moveHorizontal) > 0.01f) TitanicVoz.DarPrioridadAlTeclado();
        }
        else
        {
            moveHorizontal = 0f;
        }

        // El salto se consume en un solo frame.
        jumpRequested = jumpAction != null && jumpAction.WasPressedThisFrame();
    }
}
