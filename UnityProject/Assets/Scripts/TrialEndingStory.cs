using UnityEngine;

internal sealed class TrialEndingStory : ScriptableObject
{
    [SerializeField] private CharacterIntro.Frame[] maleEnding;
    [SerializeField] private CharacterIntro.Frame[] femaleEnding;
    internal CharacterIntro.Frame[] FramesFor(bool female) => female ? femaleEnding : maleEnding;
}
