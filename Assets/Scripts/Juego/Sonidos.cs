using System.Collections.Generic;
using UnityEngine;

// * Sonidos: toca efectos por nombre desde Resources/Audio
public class Sonidos : MonoBehaviour
{
    static Sonidos instancia;

    AudioSource efectos;
    AudioSource musica;
    Dictionary<string, List<AudioClip>> clips = new Dictionary<string, List<AudioClip>>();
    Dictionary<string, float> ultimaVez = new Dictionary<string, float>();

    void Awake()
    {
        // ! uno solo: así la música no se corta al cambiar de escena
        if (instancia != null) { Destroy(gameObject); return; }
        instancia = this;
        DontDestroyOnLoad(gameObject);
        efectos = gameObject.AddComponent<AudioSource>();
        musica = gameObject.AddComponent<AudioSource>();
        musica.loop = true;
        musica.volume = 0.5f;

        // ^ "golpe_madera_2" es variante de "golpe_madera"
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Audio"))
        {
            string nombre = QuitarNumero(clip.name);
            if (!clips.ContainsKey(nombre)) clips[nombre] = new List<AudioClip>();
            clips[nombre].Add(clip);
        }
    }

    static string QuitarNumero(string nombre)
    {
        int guion = nombre.LastIndexOf('_');
        if (guion > 0 && int.TryParse(nombre.Substring(guion + 1), out _)) return nombre.Substring(0, guion);
        return nombre;
    }

    // ~ espera: segundos antes de repetir el mismo sonido
    public static void Efecto(string nombre, float espera = 0f)
    {
        if (instancia == null || !instancia.clips.ContainsKey(nombre)) return;

        if (instancia.ultimaVez.TryGetValue(nombre, out float antes) && Time.time - antes < espera) return;
        instancia.ultimaVez[nombre] = Time.time;

        List<AudioClip> variantes = instancia.clips[nombre];
        instancia.efectos.PlayOneShot(variantes[Random.Range(0, variantes.Count)]);
    }

    public static void Musica(string nombre)
    {
        if (instancia == null || !instancia.clips.ContainsKey(nombre)) return;
        AudioClip clip = instancia.clips[nombre][0];
        if (instancia.musica.clip == clip && instancia.musica.isPlaying) return;
        instancia.musica.clip = clip;
        instancia.musica.Play();
    }

    public static void DetenerMusica()
    {
        if (instancia != null) instancia.musica.Stop();
    }
}
