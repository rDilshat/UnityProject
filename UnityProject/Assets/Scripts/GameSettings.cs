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

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && UNITY_STANDALONE_WIN)
    private static readonly System.IntPtr CurrentUser = new System.IntPtr(unchecked((int)0x80000001));

    [System.Runtime.InteropServices.DllImport("advapi32.dll", EntryPoint = "RegGetValueW",
        CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
    private static extern int ReadRegistryValue(System.IntPtr key, string subKey, string name, uint flags,
        out uint type, [System.Runtime.InteropServices.Out] byte[] data, ref uint size);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ImportPreviousWindowsSettings()
    {
        const string importedKey = "TenTrials.ImportedUnityProjectSettings";
        if (PlayerPrefs.HasKey(importedKey))
            return;

#if UNITY_EDITOR_WIN
        const string previousPath = @"Software\Unity\UnityEditor\DefaultCompany\UnityProject";
#else
        const string previousPath = @"Software\DefaultCompany\UnityProject";
#endif
        string[] stringKeys = { SkinKey, TrialProgress.SaveKey, TrialProgress.LegacyHeroKey, TrialProgress.LegacyLevelKey };
        foreach (string key in stringKeys)
        {
            if (PlayerPrefs.HasKey(key))
                continue;
            byte[] data = ReadPreviousSetting(previousPath, key, out uint type);
            if (data != null && (type == 1 || type == 3))
            {
                var encoding = type == 1 ? System.Text.Encoding.Unicode : System.Text.Encoding.UTF8;
                PlayerPrefs.SetString(key, encoding.GetString(data).TrimEnd('\0'));
            }
        }

        string[] volumeKeys = { MenuMusicKey, GameplayMusicKey, SoundEffectsKey };
        foreach (string key in volumeKeys)
        {
            if (PlayerPrefs.HasKey(key))
                continue;
            byte[] data = ReadPreviousSetting(previousPath, key, out uint type);
            if (data?.Length == sizeof(float) && (type == 3 || type == 4))
                PlayerPrefs.SetFloat(key, System.BitConverter.ToSingle(data, 0));
        }

        PlayerPrefs.SetInt(importedKey, 1);
        PlayerPrefs.Save();
    }

    private static byte[] ReadPreviousSetting(string path, string key, out uint type)
    {
        // Windows PlayerPrefs append a case-sensitive hash to the registry value name.
        uint hash = 5381;
        foreach (char character in key)
            hash = unchecked(hash * 33 ^ character);

        const uint supportedTypes = 0x1A; // REG_SZ, REG_BINARY and REG_DWORD.
        string valueName = $"{key}_h{hash}";
        uint size = 0;
        if (ReadRegistryValue(CurrentUser, path, valueName, supportedTypes, out type, null, ref size) != 0)
            return null;

        var data = new byte[size];
        return ReadRegistryValue(CurrentUser, path, valueName, supportedTypes, out type, data, ref size) == 0 ? data : null;
    }
#endif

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
