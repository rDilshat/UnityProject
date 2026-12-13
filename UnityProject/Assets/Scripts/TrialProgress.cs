using System;
using UnityEngine;

[Serializable]
internal sealed class TrialProgress
{
    internal const string SaveKey = "FiveTrials.Progress";
    internal const string LegacyHeroKey = "SelectedCharacter";
    internal const string LegacyLevelKey = "CurrentLevel";

    [Serializable]
    internal sealed class Room
    {
        public Vector2Int player;
        public Vector2Int[] stones;
        public bool completed;
        public bool alternateSpikes;
        public bool detourOpen;
        public int exitTurnsLeft;
    }

    public string hero;
    public string level;
    public Room room;

    internal static bool TryLoad(out TrialProgress progress)
    {
        progress = null;
        string json = PlayerPrefs.GetString(SaveKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                progress = JsonUtility.FromJson<TrialProgress>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
        else if (PlayerPrefs.HasKey(LegacyHeroKey) && PlayerPrefs.HasKey(LegacyLevelKey))
        {
            progress = new TrialProgress
            {
                hero = PlayerPrefs.GetString(LegacyHeroKey),
                level = PlayerPrefs.GetString(LegacyLevelKey)
            };
        }

        return progress != null &&
            (progress.hero == "male" || progress.hero == "female") &&
            !string.IsNullOrEmpty(progress.level) &&
            Application.CanStreamedLevelBeLoaded(progress.level);
    }

    internal void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }
}
