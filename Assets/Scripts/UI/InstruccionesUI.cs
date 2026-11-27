// -----------------------------------------------------------------------------
// InstruccionesUI.cs
// Muestra instrucciones en pantalla usando OnGUI (sin necesidad de Canvas).
// Pensado solo para la escena de prueba.
// -----------------------------------------------------------------------------
using UnityEngine;

public class InstruccionesUI : MonoBehaviour
{
    private GUIStyle style;

    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 18,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            style.normal.textColor = Color.white;
        }

        string texto =
            "TITANIC · Voces de esperanza — Prueba de controles\n\n" +
            "  A / ←   Mover a la izquierda\n" +
            "  D / →   Mover a la derecha\n" +
            "  Espacio   Saltar (solo en el suelo)\n\n" +
            "Si caes al vacío, reaparecerás en el inicio.";

        GUI.Box(new Rect(10, 10, 460, 180), texto, style);
    }
}
