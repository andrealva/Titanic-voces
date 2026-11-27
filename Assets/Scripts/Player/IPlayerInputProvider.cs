// -----------------------------------------------------------------------------
// IPlayerInputProvider.cs
// Interfaz que abstrae la fuente de entrada del jugador.
// Cualquier proveedor (teclado, voz, red…) la implementa para que
// PlayerMotor funcione sin depender de un método de entrada concreto.
// -----------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Contrato que debe cumplir cualquier fuente de entrada para el jugador.
/// </summary>
public interface IPlayerInputProvider
{
    /// <summary>Valor horizontal de movimiento (−1 a 1). 0 = sin movimiento.</summary>
    float MoveHorizontal { get; }

    /// <summary>Devuelve true en el frame en que se solicita un salto.</summary>
    bool JumpRequested { get; }
}
