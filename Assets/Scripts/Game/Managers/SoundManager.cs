using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gestionnaire de sons et de musiques, actif pendant tout le jeu.
/// - Se crée tout seul au lancement (aucun objet à placer dans la scène).
/// - Survit aux changements de scène (DontDestroyOnLoad).
/// - Charge les clips depuis Resources/Audio/Musics et Resources/Audio/Sounds.
/// - Les clips sont appelés par leur nom de fichier (sans extension).
/// </summary>
public class SoundManager : MonoBehaviour
{
    private const string MusicsPath = "Audio/Musics";
    private const string SoundsPath = "Audio/Sounds";
    private const int SfxPoolSize = 16;

    private const string KeyMaster = "Volume_Master";
    private const string KeyMusic = "Volume_Music";
    private const string KeySfx = "Volume_Sfx";

    public static SoundManager Instance { get; private set; }

    private readonly Dictionary<string, AudioClip> musics = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();

    // Deux sources pour pouvoir faire un fondu enchaîné entre deux musiques
    private AudioSource[] musicSources;
    private int activeMusicIndex = 0;
    private Coroutine musicFade;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();

    private float masterVolume = 1f;
    private float musicVolume = 1f;
    private float sfxVolume = 1f;

    // Volume propre à la musique en cours (paramètre de PlayMusic), multiplié par music et master
    private float currentMusicBaseVolume = 1f;

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;
    public string CurrentMusic { get; private set; }

    // ------------------------------------------------------------------
    // Création automatique
    // ------------------------------------------------------------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;

        GameObject go = new GameObject("[SoundManager]");
        go.AddComponent<SoundManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadVolumes();
        LoadClips();
        CreateSources();
    }

    // ------------------------------------------------------------------
    // Chargement
    // ------------------------------------------------------------------

    private void LoadClips()
    {
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>(MusicsPath))
            musics[clip.name] = clip;

        foreach (AudioClip clip in Resources.LoadAll<AudioClip>(SoundsPath))
            sounds[clip.name] = clip;
    }

    private void CreateSources()
    {
        musicSources = new AudioSource[2];
        for (int i = 0; i < musicSources.Length; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            musicSources[i] = src;
        }

        for (int i = 0; i < SfxPoolSize; i++)
            sfxPool.Add(CreateSfxSource());
    }

    private AudioSource CreateSfxSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.loop = false;
        src.playOnAwake = false;
        return src;
    }

    private void LoadVolumes()
    {
        masterVolume = PlayerPrefs.GetFloat(KeyMaster, 1f);
        musicVolume = PlayerPrefs.GetFloat(KeyMusic, 1f);
        sfxVolume = PlayerPrefs.GetFloat(KeySfx, 1f);
    }

    // ------------------------------------------------------------------
    // Musiques
    // ------------------------------------------------------------------

    /// <summary>Joue une musique en boucle, avec un fondu enchaîné si une autre musique tourne déjà.</summary>
    public void PlayMusic(string name, float fadeDuration = 1f, float volume = 1f)
    {
        if (!musics.TryGetValue(name, out AudioClip clip))
        {
            Debug.LogWarning($"[SoundManager] Musique introuvable : {name}");
            return;
        }

        AudioSource current = musicSources[activeMusicIndex];
        if (current.isPlaying && current.clip == clip) return;

        activeMusicIndex = 1 - activeMusicIndex;
        AudioSource next = musicSources[activeMusicIndex];
        next.clip = clip;
        next.volume = 0f;
        next.Play();

        currentMusicBaseVolume = Mathf.Clamp01(volume);
        CurrentMusic = name;

        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = StartCoroutine(CrossFade(current, next, fadeDuration));
    }

    /// <summary>Arrête la musique avec un fondu.</summary>
    public void StopMusic(float fadeDuration = 1f)
    {
        AudioSource current = musicSources[activeMusicIndex];
        CurrentMusic = null;

        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = StartCoroutine(CrossFade(current, null, fadeDuration));
    }

    public void PauseMusic() => musicSources[activeMusicIndex].Pause();
    public void ResumeMusic() => musicSources[activeMusicIndex].UnPause();

    private IEnumerator CrossFade(AudioSource from, AudioSource to, float duration)
    {
        float fromStart = from != null ? from.volume : 0f;
        float t = 0f;

        while (t < duration)
        {
            // unscaledDeltaTime : le fondu marche aussi quand le jeu est en pause (timeScale = 0)
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);

            if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
            if (to != null) to.volume = Mathf.Lerp(0f, GetMusicTargetVolume(), k);

            yield return null;
        }

        if (from != null)
        {
            from.volume = 0f;
            from.Stop();
        }
        if (to != null) to.volume = GetMusicTargetVolume();

        musicFade = null;
    }

    private float GetMusicTargetVolume() => currentMusicBaseVolume * musicVolume * masterVolume;

    // ------------------------------------------------------------------
    // Sons
    // ------------------------------------------------------------------

    /// <summary>Joue un son 2D (UI, effets globaux).</summary>
    public AudioSource PlaySound(string name, float volume = 1f, float pitch = 1f)
    {
        return PlaySoundInternal(name, volume, pitch, null);
    }

    /// <summary>Joue un son 3D à une position dans le monde.</summary>
    public AudioSource PlaySoundAt(string name, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        return PlaySoundInternal(name, volume, pitch, position);
    }

    /// <summary>Joue un son avec un pitch aléatoire, pratique pour éviter la répétition (pas, coups...).</summary>
    public AudioSource PlaySoundRandomPitch(string name, float volume = 1f, float minPitch = 0.9f, float maxPitch = 1.1f)
    {
        return PlaySoundInternal(name, volume, Random.Range(minPitch, maxPitch), null);
    }

    /// <summary>Arrête toutes les occurrences d'un son en cours.</summary>
    public void StopSound(string name)
    {
        foreach (AudioSource src in sfxPool)
        {
            if (src.isPlaying && src.clip != null && src.clip.name == name)
                src.Stop();
        }
    }

    public void StopAllSounds()
    {
        foreach (AudioSource src in sfxPool)
            src.Stop();
    }

    private AudioSource PlaySoundInternal(string name, float volume, float pitch, Vector3? position)
    {
        if (!sounds.TryGetValue(name, out AudioClip clip))
        {
            Debug.LogWarning($"[SoundManager] Son introuvable : {name}");
            return null;
        }

        float finalVolume = Mathf.Clamp01(volume) * sfxVolume * masterVolume;

        if (position.HasValue)
        {
            // Son 3D : Unity crée un objet temporaire à la position donnée et le détruit à la fin du son
            AudioSource.PlayClipAtPoint(clip, position.Value, finalVolume);
            return null;
        }

        AudioSource src = GetFreeSfxSource();
        src.clip = clip;
        src.volume = finalVolume;
        src.pitch = pitch;
        src.spatialBlend = 0f;
        src.Play();
        return src;
    }

    private AudioSource GetFreeSfxSource()
    {
        foreach (AudioSource src in sfxPool)
        {
            if (!src.isPlaying) return src;
        }

        // Toutes les sources sont occupées : on en ajoute une
        AudioSource extra = CreateSfxSource();
        sfxPool.Add(extra);
        return extra;
    }

    // ------------------------------------------------------------------
    // Volumes (sauvegardés entre deux sessions)
    // ------------------------------------------------------------------

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeyMaster, masterVolume);
        ApplyMusicVolume();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeyMusic, musicVolume);
        ApplyMusicVolume();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeySfx, sfxVolume);
    }

    private void ApplyMusicVolume()
    {
        // Pendant un fondu, la coroutine applique déjà le nouveau volume cible
        if (musicFade != null) return;

        AudioSource current = musicSources[activeMusicIndex];
        if (current.isPlaying) current.volume = GetMusicTargetVolume();
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------
    // Utilitaires
    // ------------------------------------------------------------------

    public bool HasMusic(string name) => musics.ContainsKey(name);
    public bool HasSound(string name) => sounds.ContainsKey(name);
}
