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
    [SerializeField] private AudioClip menuClick;
    [SerializeField] private AudioClip platePress;

    private static GameAudio instance;
    private bool initialized;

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

    private static void PlayMenuClick()
    {
        if (instance != null)
            instance.effects.PlayOneShot(instance.menuClick, .75f);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (initialized)
            ApplySceneAudio(scene);
    }

    private void ApplySceneAudio(Scene scene)
    {
        AudioClip desiredMusic = null;
        if (scene.name == "Rakhmatulin")
            desiredMusic = menuMusic;
        else if (scene.name.StartsWith("Level", StringComparison.Ordinal))
            desiredMusic = trialMusic;

        if (music.clip != desiredMusic)
        {
            music.Stop();
            music.clip = desiredMusic;
            if (desiredMusic != null)
                music.Play();
        }

        if (desiredMusic == null)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(PlayMenuClick);
        }
    }
}
