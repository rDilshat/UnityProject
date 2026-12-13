using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameAudio : MonoBehaviour
{
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip trialMusic;
    [SerializeField] private AudioClip endingMusic;
    [SerializeField] private AudioClip menuClick;
    [SerializeField] private AudioClip platePress;
    [SerializeField] private AudioClip openDoor;
    [SerializeField] private AudioClip maleDeath;
    [SerializeField] private AudioClip femaleDeath;

    private static GameAudio instance;
    private bool initialized;
    private bool isMenu;
    private bool endingMusicRequested;
    private float musicVolume;
    private float effectsVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        GameAudio prefab = Resources.Load<GameAudio>("TheFiveTrials/GameAudio");
        if (prefab != null)
            Instantiate(prefab);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        musicVolume = music.volume;
        effectsVolume = effects.volume;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        initialized = true;
        ApplySceneAudio(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    public static void PlayPlatePress()
    {
        if (instance != null)
            instance.effects.PlayOneShot(instance.platePress);
    }

    public static void PlayExitGateOpen()
    {
        if (instance != null && instance.openDoor != null)
            instance.effects.PlayOneShot(instance.openDoor);
    }

    public static void PlayDeath(bool female)
    {
        if (instance == null)
            return;

        AudioClip clip = female ? instance.femaleDeath : instance.maleDeath;
        if (clip != null)
            instance.effects.PlayOneShot(clip);
    }

    internal static void PlayMenuClick()
    {
        if (instance != null && instance.menuClick != null)
            instance.effects.PlayOneShot(instance.menuClick, .75f);
    }

    internal static void PlayEndingMusic()
    {
        if (instance == null || instance.endingMusic == null)
            return;

        instance.endingMusicRequested = true;
        if (instance.initialized)
            instance.SetMusic(instance.endingMusic, loop: false);
    }

    internal static void RefreshVolumes() => instance?.ApplyVolumes();

    private void ApplyVolumes()
    {
        music.volume = musicVolume * (isMenu ? GameSettings.MenuMusicVolume : GameSettings.GameplayMusicVolume);
        effects.volume = effectsVolume * GameSettings.SoundEffectsVolume;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        endingMusicRequested = false;
        if (initialized)
            ApplySceneAudio(scene);
    }

    private void ApplySceneAudio(Scene scene)
    {
        AudioClip desiredMusic = null;
        isMenu = scene.name == "Rakhmatulin";
        if (isMenu)
            desiredMusic = menuMusic;
        else if (scene.name.StartsWith("Level", StringComparison.Ordinal))
            desiredMusic = trialMusic;

        ApplyVolumes();
        SetMusic(endingMusicRequested ? endingMusic : desiredMusic, loop: !endingMusicRequested);

        if (desiredMusic == null)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(PlayMenuClick);
        }
    }

    private void SetMusic(AudioClip clip, bool loop)
    {
        music.loop = loop;
        if (music.clip == clip)
            return;

        music.Stop();
        music.clip = clip;
        if (clip != null)
            music.Play();
    }
}
