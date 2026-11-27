// -----------------------------------------------------------------------------
// CameraFollow2D.cs
// Hace que la cámara siga al jugador suavemente en 2D.
// -----------------------------------------------------------------------------
using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    [Tooltip("Transform del jugador a seguir.")]
    public Transform target;

    [Tooltip("Velocidad de suavizado del seguimiento.")]
    [SerializeField] private float smoothSpeed = 8f;

    [Tooltip("Desplazamiento respecto al jugador (por ejemplo, algo de altura extra).")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 2f, -10f);

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothed = Vector3.Lerp(transform.position, desiredPosition,
                                        smoothSpeed * Time.deltaTime);
        transform.position = smoothed;
    }
}
