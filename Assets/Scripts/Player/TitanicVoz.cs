using System.Runtime.InteropServices;
using UnityEngine;

public static class TitanicVoz
{
    private enum Orden { Ninguna, Izquierda, Derecha, Alto, Salta, Interactua, Dispara }
    private const float EsperaSalto = 0.22f;
    private static float direccion;
    private static float saltoHasta = -1f;
    private static int interaccion = -1;
    private static int disparo = -1;
    private static string ultimaOrden;

    public static float Movimiento => direccion;
    public static bool Saltar => Time.unscaledTime < saltoHasta;
    public static bool Interactuar => interaccion == Time.frameCount;
    public static bool Disparar => disparo == Time.frameCount;
    public static string UltimaOrden => ultimaOrden;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void TitanicVoiceStart();
    [DllImport("__Internal")] private static extern void TitanicVoiceStop();
    [DllImport("__Internal")] private static extern int TitanicVoiceStatus();
    [DllImport("__Internal")] private static extern int TitanicVoiceRead();
    [DllImport("__Internal")] private static extern void TitanicVoiceClear();
    public static int Estado => TitanicVoiceStatus();
    public static bool EnWeb => true;
#else
    public static int Estado => -1;
    public static bool EnWeb => false;
#endif

    public static bool MicrofonoActivo => EstadoVozActivo(Estado);

    private static bool EstadoVozActivo(int estado) => estado == 1 || estado == 2 || estado == 8;

    public static string Mensaje
    {
        get
        {
            switch (Estado)
            {
                case -1: return "Para usar el micrófono, abre la versión Web en un navegador compatible.";
                case 1: return "Esperando permiso para usar el micrófono…";
                case 2: return "Escuchando en español";
                case 3: return "Este navegador no ofrece reconocimiento de voz.";
                case 4: return "El micrófono está bloqueado. Revisa el permiso del sitio.";
                case 5: return "No se detectó un micrófono disponible.";
                case 6: return "No se pudo iniciar la voz. Revisa tu conexión e inténtalo de nuevo.";
                case 7: return "Abre el juego desde HTTPS o localhost para usar la voz.";
                case 8: return "Reconectando el micrófono…";
                default: return "Micrófono apagado";
            }
        }
    }

    public static void AlternarMicrofono()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        LimpiarOrdenes();
        if (MicrofonoActivo) TitanicVoiceStop();
        else TitanicVoiceStart();
#endif
    }

    public static void LimpiarOrdenes()
    {
        direccion = 0;
        ConfirmarSalto();
        interaccion = disparo = -1;
        ultimaOrden = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        TitanicVoiceClear();
#endif
    }

    public static void DarPrioridadAlTeclado()
    {
        direccion = 0f;
    }

    internal static void ConfirmarSalto() => saltoHasta = -1f;

    public static void LeerOrdenes(bool jugando)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!jugando || !EstadoVozActivo(Estado))
        {
            LimpiarOrdenes();
            return;
        }

        for (int i = 0; i < 12; i++)
        {
            var orden = (Orden)TitanicVoiceRead();
            if (orden == Orden.Ninguna) break;
            Aplicar(orden);
        }
#endif
    }

    private static void Aplicar(Orden orden)
    {
        ultimaOrden = orden.ToString();
        switch (orden)
        {
            case Orden.Izquierda:
            case Orden.Derecha:
                direccion = orden == Orden.Izquierda ? -1f : 1f;
                break;
            case Orden.Alto:
                direccion = 0f;
                break;
            case Orden.Salta:
                saltoHasta = Time.unscaledTime + EsperaSalto;
                break;
            case Orden.Interactua:
                ultimaOrden = "Interactúa";
                interaccion = Time.frameCount;
                break;
            case Orden.Dispara: disparo = Time.frameCount; break;
        }
    }
}
