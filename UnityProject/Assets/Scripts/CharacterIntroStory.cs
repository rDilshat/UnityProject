using UnityEngine;

internal sealed class CharacterIntroStory : ScriptableObject
{
    [SerializeField] private CharacterIntro.Frame[] femaleIntro;
    [SerializeField] private CharacterIntro.Frame[] maleIntro;

    internal CharacterIntro.Frame[] FramesFor(string hero) => hero == "female" ? femaleIntro : maleIntro;
}
