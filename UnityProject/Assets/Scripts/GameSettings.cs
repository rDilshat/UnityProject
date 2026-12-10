using UnityEngine;

internal static class GameSettings
{
    private const string MenuMusicKey = "FiveTrials.MenuMusicVolume";
    private const string GameplayMusicKey = "FiveTrials.GameplayMusicVolume";
    private const string SoundEffectsKey = "FiveTrials.SoundEffectsVolume";
    private const string SkinKey = "FiveTrials.Skin";

    internal static float MenuMusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MenuMusicKey, 1f));
    internal static float GameplayMusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(GameplayMusicKey, 1f));
    internal static float SoundEffectsVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SoundEffectsKey, 1f));
    internal static string Skin => PlayerPrefs.GetString(SkinKey, "male");

    internal static void SetMenuMusicVolume(float volume) => SetVolume(MenuMusicKey, volume);
    internal static void SetGameplayMusicVolume(float volume) => SetVolume(GameplayMusicKey, volume);
    internal static void SetSoundEffectsVolume(float volume) => SetVolume(SoundEffectsKey, volume);

    internal static void SetSkin(string skin)
    {
        PlayerPrefs.SetString(SkinKey, skin);
        PlayerPrefs.Save();
    }

    private static void SetVolume(string key, float volume)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(volume));
        GameAudio.RefreshVolumes();
    }
}
