using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class TitanicAudio : MonoBehaviour
{
    public enum Efecto
    {
        Salto, Aterrizaje, Paso1, Paso2, DisparoJugador, DisparoEnemigo, AvisoEnemigo,
        BalaCerca, Rebote, HeridaJugador, ImpactoEnemigo, RecogerPistola, AvisoPasajero,
        RecogerChaleco, Rescate, Valvula, PuntoSeguro, NivelCompleto, JuegoCompleto,
        Derrota, Caida, Menu, AmbienteCubierta, AmbienteMaquinas
    }

    private static TitanicAudio instancia;
    private const string Preferencia = "Titanic.SonidoActivo";
    private readonly Dictionary<Efecto, AudioClip> clips = new Dictionary<Efecto, AudioClip>();
    private AudioSource efectos;
    private AudioSource ambiente;
    private bool silenciado;

    public static bool SonidoActivo => instancia != null && !instancia.silenciado;

    private void Awake()
    {
        instancia = this;
        silenciado = PlayerPrefs.GetInt(Preferencia, 1) == 0;
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Titanic/Sonido"))
        {
            if (Enum.TryParse(clip.name, out Efecto efecto)) clips[efecto] = clip;
        }
        efectos = CrearFuente(false);
        efectos.volume = 0.78f;
        ambiente = CrearFuente(true);
        ambiente.volume = 0f;
    }

    private AudioSource CrearFuente(bool repetir)
    {
        var fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.loop = repetir;
        return fuente;
    }

    private void Update()
    {
        float volumen = 0f;
        if (!silenciado)
            volumen = TitanicMenu.Pausado ? 0.035f : TitanicVoz.MicrofonoActivo ? 0.12f : 0.25f;
        ambiente.volume = Mathf.MoveTowards(ambiente.volume, volumen, Time.unscaledDeltaTime * 0.5f);
    }

    public static void Reproducir(Efecto efecto, float volumen = 1f)
    {
        if (!SonidoActivo || !instancia.clips.TryGetValue(efecto, out AudioClip clip)) return;
        float nivelVoz = TitanicVoz.MicrofonoActivo ? 0.78f : 1f;
        instancia.efectos.PlayOneShot(clip, Mathf.Clamp01(volumen) * nivelVoz);
    }

    public static void ElegirAmbiente(Efecto? efecto)
    {
        if (instancia == null) return;
        AudioClip clip = null;
        if (efecto.HasValue) instancia.clips.TryGetValue(efecto.Value, out clip);

        if (instancia.ambiente.clip == clip) return;
        instancia.ambiente.Stop();
        instancia.ambiente.clip = clip;
        instancia.ambiente.volume = 0f;
        if (clip != null) instancia.ambiente.Play();
    }

    public static void AlternarSonido()
    {
        if (instancia == null) return;
        instancia.silenciado = !instancia.silenciado;
        PlayerPrefs.SetInt(Preferencia, instancia.silenciado ? 0 : 1);
        PlayerPrefs.Save();
        if (instancia.silenciado)
        {
            instancia.efectos.Stop();
            instancia.ambiente.volume = 0f;
        }
        else Reproducir(Efecto.Menu, 0.6f);
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }
}
