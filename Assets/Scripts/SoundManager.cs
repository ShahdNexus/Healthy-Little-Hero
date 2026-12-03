using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Volumes")]
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float loopVolume = 0.6f;
    [Range(0f, 1f)] public float bgmVolume = 0.25f;

    [Header("Background Music Clip Names (in Resources/Audio)")]
    public string introBgmName = "intro";
    public string recycleBgmName = "recycle";
    public string hygieneBgmName = "morning-good";
    public string kitchenBgmName = "kitchen";

    [Header("Custom Sound Effects (Optional)")]
    public AudioSource customSfxSource;
    public AudioClip[] correctSounds;
    public AudioClip[] wrongSounds;

    private AudioSource sfxSource;
    private AudioSource bgmSource;
    private string currentBgmName = "";

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
    private readonly Dictionary<string, float> lastPlayTime = new Dictionary<string, float>();

    private static readonly HashSet<string> buttonsWithOwnSound = new HashSet<string>
    {
        "SoapButton", "ToothbrushButton", "FaucetClickArea", "FaucetCloseButton"
    };

    private static readonly Dictionary<string, string> loopWhileActive = new Dictionary<string, string>
    {
        { "WaterFlow", "water" }
    };

    private static void EnsureInstance()
    {
        if (Instance != null) return;

        SoundManager existing = FindFirstObjectByType<SoundManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            Instance = existing;
            return;
        }

        GameObject go = new GameObject("SoundManager");
        go.AddComponent<SoundManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = bgmVolume;

        if (customSfxSource == null)
        {
            customSfxSource = sfxSource;
        }

        AudioClip[] loadedClips = Resources.LoadAll<AudioClip>("Audio");
        foreach (AudioClip clip in loadedClips)
        {
            if (clip != null)
            {
                clips[clip.name] = clip;
            }
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    void Start()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid())
        {
            string targetBgm = ResolveBgmForScene(active.name);
            if (!string.IsNullOrEmpty(targetBgm))
            {
                PlayMusicInternal(targetBgm, 1f);
            }
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            Instance = null;
        }
    }

    public static void PlayMusic(string clipName, float volumeScale = 1f)
    {
        EnsureInstance();
        if (Instance == null) return;
        Instance.PlayMusicInternal(clipName, volumeScale);
    }

    public static void StopMusic()
    {
        if (Instance == null || Instance.bgmSource == null) return;
        Instance.bgmSource.Stop();
        Instance.currentBgmName = "";
    }

    private void PlayMusicInternal(string clipName, float volumeScale)
    {
        if (string.IsNullOrEmpty(clipName))
        {
            StopMusic();
            return;
        }

        if (!clips.TryGetValue(clipName, out AudioClip clip) || clip == null)
        {
            return;
        }

        if (currentBgmName == clipName && bgmSource.isPlaying)
        {
            bgmSource.volume = bgmVolume * volumeScale;
            return;
        }

        currentBgmName = clipName;
        bgmSource.clip = clip;
        bgmSource.volume = bgmVolume * volumeScale;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    private string ResolveBgmForScene(string sceneName)
    {
        string lower = sceneName.ToLower();

        if (lower.Contains("kitchen") || lower.Contains("food") || lower.Contains("cook") || lower.Contains("healthy"))
        {
            if (!string.IsNullOrEmpty(kitchenBgmName) && clips.ContainsKey(kitchenBgmName))
                return kitchenBgmName;
        }
        else if (lower.Contains("recycl") || lower.Contains("park") || lower.Contains("trash"))
        {
            if (!string.IsNullOrEmpty(recycleBgmName) && clips.ContainsKey(recycleBgmName))
                return recycleBgmName;
        }
        else if (lower.Contains("hygiene") || lower.Contains("wash") || lower.Contains("bath") || lower.Contains("teeth") || lower.Contains("hand") || lower.Contains("morning"))
        {
            if (!string.IsNullOrEmpty(hygieneBgmName) && clips.ContainsKey(hygieneBgmName))
                return hygieneBgmName;
        }

        if (!string.IsNullOrEmpty(introBgmName) && clips.ContainsKey(introBgmName))
            return introBgmName;

        return "";
    }

    public void PlayCorrect()
    {
        if (correctSounds == null || correctSounds.Length == 0)
        {
            Play("correct");
            return;
        }

        AudioSource targetSource = customSfxSource != null ? customSfxSource : sfxSource;
        if (targetSource == null) return;

        int randomIndex = Random.Range(0, correctSounds.Length);
        if (correctSounds[randomIndex] != null)
        {
            targetSource.PlayOneShot(correctSounds[randomIndex], sfxVolume);
        }
    }

    public void PlayWrong()
    {
        if (wrongSounds == null || wrongSounds.Length == 0)
        {
            Play("wrong");
            return;
        }

        AudioSource targetSource = customSfxSource != null ? customSfxSource : sfxSource;
        if (targetSource == null) return;

        int randomIndex = Random.Range(0, wrongSounds.Length);
        if (wrongSounds[randomIndex] != null)
        {
            targetSource.PlayOneShot(wrongSounds[randomIndex], sfxVolume);
        }
    }

    public static void Play(string clipName, float volume = 1f)
    {
        EnsureInstance();
        if (Instance == null) return;
        Instance.PlayInternal(clipName, volume);
    }

    public static void StartLoop(string clipName)
    {
        EnsureInstance();
        if (Instance == null) return;
        Instance.StartLoopInternal(clipName);
    }

    public static void StopLoop(string clipName)
    {
        if (Instance == null) return;
        if (Instance.loops.TryGetValue(clipName, out AudioSource source) && source != null)
            source.Stop();
    }

    public static void StopAllLoops()
    {
        if (Instance == null) return;
        foreach (AudioSource source in Instance.loops.Values)
        {
            if (source != null)
                source.Stop();
        }
    }

    private void PlayInternal(string clipName, float volume)
    {
        if (!clips.TryGetValue(clipName, out AudioClip clip) || clip == null)
        {
            Debug.LogWarning($"[SoundManager] Clip not found in Resources/Audio: '{clipName}'");
            return;
        }

        if (lastPlayTime.TryGetValue(clipName, out float last) && Time.unscaledTime - last < 0.05f)
            return;

        lastPlayTime[clipName] = Time.unscaledTime;
        sfxSource.PlayOneShot(clip, volume * sfxVolume);
    }

    private void StartLoopInternal(string clipName)
    {
        if (!clips.TryGetValue(clipName, out AudioClip clip) || clip == null)
        {
            Debug.LogWarning($"[SoundManager] Loop clip not found in Resources/Audio: '{clipName}'");
            return;
        }

        if (!loops.TryGetValue(clipName, out AudioSource source) || source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = clip;
            loops[clipName] = source;
        }

        source.volume = loopVolume;

        if (!source.isPlaying)
            source.Play();
    }

    private void OnSceneUnloaded(Scene scene)
    {
        StopAllLoops();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string targetBgm = ResolveBgmForScene(scene.name);
        if (!string.IsNullOrEmpty(targetBgm))
        {
            PlayMusicInternal(targetBgm, 1f);
        }

        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            if (buttonsWithOwnSound.Contains(button.gameObject.name))
                continue;

            button.onClick.AddListener(() => Play("click"));
        }

        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Transform t in transforms)
        {
            if (t.gameObject.scene != scene)
                continue;

            if (loopWhileActive.TryGetValue(t.gameObject.name, out string loopName) &&
                t.GetComponent<LoopSoundWhileActive>() == null)
            {
                LoopSoundWhileActive looper = t.gameObject.AddComponent<LoopSoundWhileActive>();
                looper.clipName = loopName;

                if (t.gameObject.activeInHierarchy)
                    StartLoop(loopName);
            }
        }
    }
}