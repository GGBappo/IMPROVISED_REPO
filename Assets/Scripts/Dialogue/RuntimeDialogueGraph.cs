using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.UI;

public class RuntimeDialogueGraph : ScriptableObject
{
    public string EntryNodeID;
    public List<RuntimeDialogueNode> AllNodes = new List<RuntimeDialogueNode>();
}

[Serializable]
public class RuntimeDialogueNode
{
    public string NodeID;
    public DialogueCharacter Speaker;
    public CharacterFeeling Feeling;
    public string DialogueText;
    public List<ChoiceData> Choices = new List<ChoiceData>();
    public ActionData Action;
    public bool IsEnvironmentSetting;
    public Sprite EnvironmentBackground;
    public string NextNodeID;
    // although now we have dialoge character storing this data
    // im keeping these as fallbacks when a dialoge character objcet is not given
    public string SpeakerName;
    public Sprite SpeakerImage;
}

[Serializable]
public class ChoiceData
{
    public string ChoiceText;
    public string DestinationNodeID;
}

[Serializable]
public class ActionData
{
    public ActionNodeType Action;

    public StartMenuState startMenuState;
    public DialogueBoxPosition dialogueBoxPosition;
}