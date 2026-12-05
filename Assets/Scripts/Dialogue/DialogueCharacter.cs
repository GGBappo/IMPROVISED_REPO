using System;
using System.Collections.Generic;
using UnityEngine;

// would an enum acc be the best method for this?
// i think it would get really big if we do different 
// feelings like neutral 1, 2, 3 etc
// it might work for now though so o7
public enum CharacterFeeling
{
    Neutral,
    Happy,
    Sad,
    Angry,
    Surprised
}

[Serializable]
public class DialogueCharacterSprite
{
    public CharacterFeeling Feeling;
    public Sprite Sprite;
}

[CreateAssetMenu(fileName = "NewDialogueCharacter", menuName = "Dialogue/Character")]
public class DialogueCharacter : ScriptableObject
{
    [SerializeField] private string characterName;
    [Header("Headcanon portrait")]
    [Tooltip("Portrait shown inside the dialogue box.")]
    [SerializeField] private Sprite defaultSprite;
    [SerializeField] private List<DialogueCharacterSprite> feelingSprites = new List<DialogueCharacterSprite>();
    [Header("Full-body actor")]
    [Tooltip("Full-body sprite shown in the scene. This is intentionally separate from the dialogue portrait.")]
    [SerializeField] private Sprite actorDefaultSprite;
    [SerializeField] private List<DialogueCharacterSprite> actorFeelingSprites = new List<DialogueCharacterSprite>();
    [SerializeField] private AudioClip printNoise;
    [SerializeField] private List<AudioClip> voiceLines = new List<AudioClip>();

    public string CharacterName => characterName;
    public Sprite DefaultSprite => defaultSprite;
    public AudioClip PrintNoise => printNoise;
    public IReadOnlyList<AudioClip> VoiceLines => voiceLines;

    public Sprite GetSprite(CharacterFeeling feeling)
    {
        foreach (var feelingSprite in feelingSprites)
        {
            if (feelingSprite != null && feelingSprite.Feeling == feeling && feelingSprite.Sprite != null)
            {
                return feelingSprite.Sprite;
            }
        }

        return defaultSprite;
    }

    public Sprite GetActorSprite(CharacterFeeling feeling)
    {
        foreach (var feelingSprite in actorFeelingSprites)
        {
            if (feelingSprite != null && feelingSprite.Feeling == feeling && feelingSprite.Sprite != null)
            {
                return feelingSprite.Sprite;
            }
        }

        return actorDefaultSprite;
    }
}
