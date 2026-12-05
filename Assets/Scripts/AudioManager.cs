using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Background Music")]
    public AudioClip bgmMainMenu;
    public AudioClip bgmMorningAfternoon;
    public AudioClip bgmNight;
    public AudioClip bgmMonster;

    [Header("Sound Effects")]
    public AudioClip sfxUIInteraction;
    public AudioClip sfxTimeSeedsReverse;
    public AudioClip sfxPlayerWalk;
    public AudioClip sfxPlantSeed;
    public AudioClip sfxHarvestCrop;
    public AudioClip sfxMonsterWalk;
    public AudioClip sfxMonsterDestroyPlants;
    public AudioClip sfxMonsterCatchFlashReverse;
    public AudioClip sfxMonsterSpawnTelegraph;
    public AudioClip sfxMonsterStunThorns;
    public AudioClip sfxMonsterDeadBurning;

    [Header("Volume Settings")]
    [Range(0f, 1f)] public float bgmVolume = 0.45f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;
    public float crossfadeDuration = 0.75f;

    private AudioSource bgmSourceA;
    private AudioSource bgmSourceB;
    private AudioSource sfxSource;
    private bool usingSourceA = true;
    private AudioClip currentBgmClip;
    private Coroutine fadeCoroutine;

    private bool isNightPhase;
    private int activeMonsterCount;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Instance.CopyMissingClipsFrom(this);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetupAudioSources();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        RefreshMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void SetupAudioSources()
    {
        bgmSourceA = gameObject.AddComponent<AudioSource>();
        bgmSourceA.loop = true;
        bgmSourceA.playOnAwake = false;
        bgmSourceA.volume = 0f;

        bgmSourceB = gameObject.AddComponent<AudioSource>();
        bgmSourceB.loop = true;
        bgmSourceB.playOnAwake = false;
        bgmSourceB.volume = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = 1f;
    }

    private void CopyMissingClipsFrom(AudioManager other)
    {
        if (bgmMainMenu == null) bgmMainMenu = other.bgmMainMenu;
        if (bgmMorningAfternoon == null) bgmMorningAfternoon = other.bgmMorningAfternoon;
        if (bgmNight == null) bgmNight = other.bgmNight;
        if (bgmMonster == null) bgmMonster = other.bgmMonster;

        if (sfxUIInteraction == null) sfxUIInteraction = other.sfxUIInteraction;
        if (sfxTimeSeedsReverse == null) sfxTimeSeedsReverse = other.sfxTimeSeedsReverse;
        if (sfxPlayerWalk == null) sfxPlayerWalk = other.sfxPlayerWalk;
        if (sfxPlantSeed == null) sfxPlantSeed = other.sfxPlantSeed;
        if (sfxHarvestCrop == null) sfxHarvestCrop = other.sfxHarvestCrop;
        if (sfxMonsterWalk == null) sfxMonsterWalk = other.sfxMonsterWalk;
        if (sfxMonsterDestroyPlants == null) sfxMonsterDestroyPlants = other.sfxMonsterDestroyPlants;
        if (sfxMonsterCatchFlashReverse == null) sfxMonsterCatchFlashReverse = other.sfxMonsterCatchFlashReverse;
        if (sfxMonsterSpawnTelegraph == null) sfxMonsterSpawnTelegraph = other.sfxMonsterSpawnTelegraph;
        if (sfxMonsterStunThorns == null) sfxMonsterStunThorns = other.sfxMonsterStunThorns;
        if (sfxMonsterDeadBurning == null) sfxMonsterDeadBurning = other.sfxMonsterDeadBurning;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshMusicForScene(scene.name);
    }

    public void RefreshMusicForScene(string sceneName)
    {
        activeMonsterCount = 0;

        if (sceneName == "MainMenu")
        {
            isNightPhase = false;
            PlayBGM(bgmMainMenu, 0.5f);
            return;
        }

        if (TimeManager.Instance != null)
        {
            isNightPhase = TimeManager.Instance.currentTime == TimeManager.TimeOfDay.Malam;
        }
        else
        {
            isNightPhase = false;
        }

        UpdateGameplayBGM(0.6f);
    }

    public void OnPhaseChanged(TimeManager.TimeOfDay phase)
    {
        isNightPhase = (phase == TimeManager.TimeOfDay.Malam);
        if (SceneManager.GetActiveScene().name == "MainMenu") return;
        UpdateGameplayBGM(crossfadeDuration);
    }

    public void NotifyMonsterSpawned()
    {
        activeMonsterCount++;
        if (SceneManager.GetActiveScene().name == "MainMenu") return;
        UpdateGameplayBGM(0.35f);
    }

    public void NotifyMonsterGone()
    {
        activeMonsterCount = Mathf.Max(0, activeMonsterCount - 1);
        if (SceneManager.GetActiveScene().name == "MainMenu") return;
        UpdateGameplayBGM(0.6f);
    }

    private void UpdateGameplayBGM(float fadeTime)
    {
        if (activeMonsterCount > 0 && bgmMonster != null)
        {
            PlayBGM(bgmMonster, fadeTime);
        }
        else if (isNightPhase && bgmNight != null)
        {
            PlayBGM(bgmNight, fadeTime);
        }
        else
        {
            PlayBGM(bgmMorningAfternoon, fadeTime);
        }
    }

    public void PlayBGM(AudioClip clip, float fadeTime = -1f)
    {
        if (clip == null) return;
        if (currentBgmClip == clip)
        {
            AudioSource active = usingSourceA ? bgmSourceA : bgmSourceB;
            if (active != null && !active.isPlaying)
            {
                active.volume = bgmVolume;
                active.Play();
            }
            return;
        }

        currentBgmClip = clip;
        float duration = fadeTime >= 0f ? fadeTime : crossfadeDuration;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        fadeCoroutine = StartCoroutine(CrossfadeBGM(clip, duration));
    }

    private IEnumerator CrossfadeBGM(AudioClip nextClip, float duration)
    {
        AudioSource outgoing = usingSourceA ? bgmSourceA : bgmSourceB;
        AudioSource incoming = usingSourceA ? bgmSourceB : bgmSourceA;
        usingSourceA = !usingSourceA;

        incoming.clip = nextClip;
        incoming.volume = 0f;
        incoming.Play();

        float startOutVol = outgoing.isPlaying ? outgoing.volume : 0f;

        if (duration <= 0.01f)
        {
            outgoing.Stop();
            outgoing.volume = 0f;
            incoming.volume = bgmVolume;
            fadeCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            incoming.volume = Mathf.Lerp(0f, bgmVolume, t);
            if (outgoing.isPlaying)
            {
                outgoing.volume = Mathf.Lerp(startOutVol, 0f, t);
            }
            yield return null;
        }

        incoming.volume = bgmVolume;
        outgoing.Stop();
        outgoing.volume = 0f;
        fadeCoroutine = null;
    }

    private void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
    }

    public void PlayUIInteraction() => PlaySFX(sfxUIInteraction, 0.9f);
    public void PlayTimeSeedReverse() => PlaySFX(sfxTimeSeedsReverse, 1f);
    public void PlayPlayerWalk() => PlaySFX(sfxPlayerWalk, 0.55f);
    public void PlayPlantSeed() => PlaySFX(sfxPlantSeed, 0.9f);
    public void PlayHarvestCrop() => PlaySFX(sfxHarvestCrop, 0.95f);
    public void PlayMonsterWalk() => PlaySFX(sfxMonsterWalk, 0.65f);
    public void PlayMonsterDestroyPlants() => PlaySFX(sfxMonsterDestroyPlants, 1f);
    public void PlayMonsterCatch() => PlaySFX(sfxMonsterCatchFlashReverse, 1f);
    public void PlayMonsterTelegraph() => PlaySFX(sfxMonsterSpawnTelegraph, 0.95f);
    public void PlayMonsterStun() => PlaySFX(sfxMonsterStunThorns, 1f);
    public void PlayMonsterDead() => PlaySFX(sfxMonsterDeadBurning, 1f);
}
