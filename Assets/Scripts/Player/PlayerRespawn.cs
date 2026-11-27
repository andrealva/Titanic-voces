// -----------------------------------------------------------------------------
// PlayerRespawn.cs
// Reaparece al jugador en su posición inicial cuando cae por debajo
// de un umbral en Y.
// -----------------------------------------------------------------------------
using UnityEngine;

public class PlayerRespawn : MonoBehaviour
{
    [Tooltip("Coordenada Y por debajo de la cual el jugador reaparece.")]
    [SerializeField] private float fallThreshold = -10f;

    public event System.Action Reaparecido;

    private Vector3 spawnPosition;
    private Vector3 puntoSeguro;
    private Rigidbody2D rb;

    private void Awake()
    {
        spawnPosition = transform.position;
        puntoSeguro = spawnPosition;
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (TitanicMenu.Pausado) return;
        if (transform.position.y < fallThreshold)
        {
            TitanicAudio.Reproducir(TitanicAudio.Efecto.Caida);
            Respawn();
        }
    }

    public void FijarPuntoSeguro(Vector3 posicion)
    {
        puntoSeguro = posicion;
    }

    public void ReiniciarDesdeInicio()
    {
        puntoSeguro = spawnPosition;
        Respawn();
    }

    /// <summary>Devuelve al jugador al último punto seguro y reinicia su velocidad.</summary>
    public void Respawn()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = puntoSeguro;
        }
        transform.position = puntoSeguro;
        Reaparecido?.Invoke();
    }
}
