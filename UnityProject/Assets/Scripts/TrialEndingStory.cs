using System;
using UnityEngine;

internal sealed class TrialEndingStory : ScriptableObject
{
    [SerializeField] private CharacterIntro.Frame[] maleEnding;
    [SerializeField] private CharacterIntro.Frame[] femaleEnding;
    [SerializeField, TextArea(4, 12)] private string credits;

    internal CharacterIntro.Frame[] FramesFor(bool female)
    {
        CharacterIntro.Frame[] ending = female ? femaleEnding : maleEnding;
        var frames = new CharacterIntro.Frame[ending.Length + 1];
        Array.Copy(ending, frames, ending.Length);
        frames[ending.Length] = new CharacterIntro.Frame { caption = credits, motion = CharacterIntro.FrameMotion.Credits };
        return frames;
    }
}
