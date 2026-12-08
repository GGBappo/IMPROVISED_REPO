using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;
using static RuntimeSettings;
using System.Linq;
using System;
using UnityEngine.EventSystems;

public enum DialogueBoxPosition
{
    Default,
    Up
}

/// <summary>
/// IPointerClickHandler -> event Action Clicked -> DialogueManager.AdvanceDialogue
/// Converts pointer clicks on the dialogue box into graph advancement.
/// </summary>
public sealed class DialogueBoxClickHandler : MonoBehaviour, IPointerClickHandler
{
    /// <summary>
    /// event Action Clicked
    /// </summary>
    public event Action Clicked;

    /// <summary>
    /// void OnPointerClick(PointerEventData) -> Clicked.Invoke()
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        Clicked?.Invoke();
    }
}

public class DialogueManager : MonoBehaviour
{
    #region public fields
    [Header("Dialogue Graph")]
    public RuntimeDialogueGraph runtimeDialogueGraph;

    [Header("Dialogue UI")]
    public GameObject dialogueUIPrefab;
    public TextMeshProUGUI speakerNameText;
    public TextMeshProUGUI dialogueText;
    public Image dialogueBox;
    public Button choiceButtonPrefab;
    public Transform choiceButtonContainer;
    public Image dialogueSpeakerImage;
    public CharacterSpriteActor characterSpritePrefab;
    public Transform characterContainer;
    public EnvironmentBackgroundController environmentBackgroundController;
    public float characterSpacing = 2.5f;
    public float characterScale = 0.35f;

    [Header("Dialogue Settings")]
    public Vector2 dialogueUIDefaultPosition;
    public Vector2 dialogueUIUpPosition;
    #endregion

    #region private fields
    private readonly Dictionary<DialogueCharacter, CharacterSpriteActor> _characterActors = new Dictionary<DialogueCharacter, CharacterSpriteActor>();
    private Dictionary<string, RuntimeDialogueNode> _nodeLookup = new Dictionary<string, RuntimeDialogueNode>();
    private readonly List<CharacterSpriteActor> _characterActorOrder = new List<CharacterSpriteActor>();
    private GlobalStateType _stateBeforeDialogue = GlobalStateType.Active;
    private RuntimeDialogueNode currentNode;
    private bool isPrinting = false;
    private bool _hasStoredState;
    private Tween _textPrint;
    private WavyTextEffect _dialogueWavyEffect;
    private float _dialogueClickLockedUntil; // blocks advance dialogue for a short time after moving the dialogue box to prevent accidental clicks
    #endregion

    #region unity methods
    private DialogueBoxClickHandler _dialogueBoxClickHandler;

    private void OnEnable()
    {
        GameEvents.OnRequestShowDialogueUI += ShowDialogueUI;
        GameEvents.OnRequestHideDialogueUI += HideDialogueUI;
        GameEvents.OnRequestDialogueStart += StartDialogue;
        GameEvents.OnDialogueButtonPressed += AdvanceDialogue;
        GameEvents.OnRequestDialogueEnd += EndDialogue;
        GameEvents.OnGlobalStateChanged += TrackState;
        GameEvents.OnDialogueBoxMove += MoveDialogueBoxPosition;
    }

    private void OnDisable()
    {
        GameEvents.OnRequestShowDialogueUI -= ShowDialogueUI;
        GameEvents.OnRequestHideDialogueUI -= HideDialogueUI;
        GameEvents.OnRequestDialogueStart -= StartDialogue;
        GameEvents.OnDialogueButtonPressed -= AdvanceDialogue;
        GameEvents.OnRequestDialogueEnd -= EndDialogue;
        GameEvents.OnGlobalStateChanged -= TrackState;
        GameEvents.OnDialogueBoxMove -= MoveDialogueBoxPosition;

        if (_dialogueBoxClickHandler != null)
        {
            _dialogueBoxClickHandler.Clicked -= AdvanceDialogue;
        }
    }

    private void Start()
    {
        RebuildNodeLookup();
        dialogueBox.rectTransform.anchoredPosition = dialogueUIDefaultPosition;
        EnsureCharacterContainer();
        InstallDialogueBoxClickHandler();
        InstallDialogueWavyEffect();
        EnsureEnvironmentBackgroundController();
    }

    /// <summary>
    /// This method checks if the mouse pointer is currently over the dialogue UI elements.
    /// It uses RectTransformUtility to determine if the mouse position is within the bounds of the
    /// dialogue box's RectTransform, taking into account the camera used for UI rendering.
    /// If the dialogue box is not assigned, it returns false.
    /// </summary>
    private void InstallDialogueBoxClickHandler()
    {
        if (dialogueBox == null)
        {
            Debug.LogError("[DialogueManager] Dialogue box is not assigned.");
            return;
        }

        _dialogueBoxClickHandler = dialogueBox.GetComponent<DialogueBoxClickHandler>();
        if (_dialogueBoxClickHandler == null)
        {
            _dialogueBoxClickHandler = dialogueBox.gameObject.AddComponent<DialogueBoxClickHandler>();
        }

        _dialogueBoxClickHandler.Clicked -= AdvanceDialogue;
        _dialogueBoxClickHandler.Clicked += AdvanceDialogue;
    }

    /// <summary>
    /// This method ensures that TMP wavy effect data is handled by a dedicated effect component.
    /// </summary>
    private void InstallDialogueWavyEffect()
    {
        if (dialogueText == null)
        {
            return;
        }

        _dialogueWavyEffect = dialogueText.GetComponent<WavyTextEffect>();
        if (_dialogueWavyEffect == null)
        {
            _dialogueWavyEffect = dialogueText.gameObject.AddComponent<WavyTextEffect>();
        }
    }

    /// <summary>
    /// This method ensures that the EnvironmentBackgroundController is present in the scene.
    /// </summary>
    private void EnsureEnvironmentBackgroundController()
    {
        if (environmentBackgroundController == null)
        {
            var controllerObject = new GameObject("EnvironmentBackgroundController");
            environmentBackgroundController = controllerObject.AddComponent<EnvironmentBackgroundController>();
        }
    }

    #endregion
    
    #region dialogue controls
    
    private void ShowDialogueUI()
    {
        dialogueUIPrefab.SetActive(true);
        
    }
    
    private void HideDialogueUI()
    {
        dialogueUIPrefab.SetActive(false);
    }

    public void MoveDialogueBoxPosition(DialogueBoxPosition dialogueBoxPosition)
    {
        _dialogueClickLockedUntil = Time.unscaledTime + 0.25f;
        Debug.Log($"[DialogueManager] Moving Dialogue box to {dialogueBoxPosition} position");
        switch (dialogueBoxPosition)
        {
            case DialogueBoxPosition.Default:
                dialogueBox.rectTransform.DOAnchorPos(dialogueUIDefaultPosition, defaultTweenDuration).SetEase(Ease.OutSine);
                break;
            case DialogueBoxPosition.Up:
                Debug.Log(dialogueUIUpPosition);
                dialogueBox.rectTransform.DOAnchorPos(dialogueUIUpPosition, defaultTweenDuration).SetEase(Ease.OutSine);
                break;
        }
    }
    #endregion

    #region graph navigation
    /// <summary>
    /// This method rebuilds the flat list of nodes by mapping them to a dictionary using their IDs.
    /// </summary>
    private void RebuildNodeLookup()
    {
        _nodeLookup.Clear();

        if (runtimeDialogueGraph == null || runtimeDialogueGraph.AllNodes == null)
        {
            return;
        }

        // populate the node lookup dictionary for quick access to nodes by their ID
        foreach (var node in runtimeDialogueGraph.AllNodes)
        {
            if (!string.IsNullOrEmpty(node.NodeID))
            {
                _nodeLookup[node.NodeID] = node;
            }
        }
    }


    /// <summary>
    /// This method starts the dialogue from the first node in the dictionary.
    /// </summary>
    /// <param name="dialogueGraph"></param>
    /// <param name="nodeID"></param>
    public void StartDialogue(RuntimeDialogueGraph dialogueGraph, string nodeID = null)
    {
        // it is possible to set a runtime dialogue in the inspector for this manager
        // im thinking a tutorial would be a good implemenation for this
        // however, if a runtime dialogue graph is provided (which most of the time will be the case)
        // then we'll set it and rebuild the nodes
        if (dialogueGraph != null && dialogueGraph != runtimeDialogueGraph)
        {
            runtimeDialogueGraph = dialogueGraph;
            RebuildNodeLookup();
        }

        if (runtimeDialogueGraph == null)
        {
            EndDialogue();
            return;
        }

        if (_nodeLookup.Count == 0)
        {
            RebuildNodeLookup();
        }

        // if we arent given a nodeID to start from, we'll assume it from the entry node
        if (string.IsNullOrEmpty(nodeID))
        {
            nodeID = runtimeDialogueGraph.EntryNodeID;
        }

        // if nodeID ISNT empty, we'll start from it
        if (!string.IsNullOrEmpty(nodeID))
        {
            ShowNode(nodeID);
        }

        else if (currentNode != null && !string.IsNullOrEmpty(currentNode.NextNodeID))
        {
            ShowNode(currentNode.NextNodeID);
        }
        else
        {
            EndDialogue();
        }
    }

    public void StartDialogue(string nodeID)
    {
        StartDialogue(runtimeDialogueGraph, nodeID);
    }

    public void AdvanceDialogue()
    {
        // blocks any clicks while the dialogue box is moving
        if (Time.unscaledTime < _dialogueClickLockedUntil)
        {
            return;
        }

        // if the text is still printing, we'll complete it
        if (_textPrint != null && _textPrint.IsActive() && !_textPrint.IsComplete())
        {
            _textPrint.Complete(); 
        
            dialogueText.maxVisibleCharacters = 99999; 
        
            return; 
        }
        
        if (currentNode == null)
        {
            StartDialogue(runtimeDialogueGraph, runtimeDialogueGraph != null ? runtimeDialogueGraph.EntryNodeID : null);
            return;
        }

        if (currentNode.Choices != null && currentNode.Choices.Count > 0)
        {
            return;
        }

        if (!string.IsNullOrEmpty(currentNode.NextNodeID))
        {
            ShowNode(currentNode.NextNodeID);
        }
        else
        {
            EndDialogue();
        }
    }

    private void ShowNode(string nodeID)
    {
        if (_textPrint != null)
        {
            _textPrint.Kill(); 
        }

        foreach (Transform child in choiceButtonContainer)
        {
            Destroy(child.gameObject);
        }

        if (!_hasStoredState)
        {
            _hasStoredState = true;
            GameEvents.GlobalStateChanged(GlobalStateType.Dialogue);
        }

        if (!_nodeLookup.ContainsKey(nodeID))
        {
            EndDialogue();
            return;
        }

        currentNode = _nodeLookup[nodeID];

        if (currentNode.IsEnvironmentSetting)
        {
            EnsureEnvironmentBackgroundController();
            environmentBackgroundController.SetBackground(currentNode.EnvironmentBackground);

            if (!string.IsNullOrEmpty(currentNode.NextNodeID))
            {
                ShowNode(currentNode.NextNodeID);
            }
            else
            {
                EndDialogue();
            }
            return;
        }

        dialogueUIPrefab.SetActive(true);
        UpdateCharacterSprite(currentNode);

        if (speakerNameText != null)
        {
            // choose either the character name from the DialogueCharacter or the fallback name from the node
            speakerNameText.text = currentNode.Speaker != null
                ? currentNode.Speaker.CharacterName
                : currentNode.SpeakerName;
        }

        if (dialogueSpeakerImage != null)
        {
            // choose either the character sprite from the DialogueCharacter or the fallback sprite from the node
            dialogueSpeakerImage.sprite = currentNode.Speaker != null
                ? currentNode.Speaker.DefaultSprite
                : currentNode.SpeakerImage;
        }

        if (dialogueText != null)
        {
            var parsedText = DialogueTextParser.Parse(currentNode.DialogueText);
            dialogueText.text = parsedText.RichText;
            dialogueText.maxVisibleCharacters = 0;
            dialogueText.ForceMeshUpdate();

            if (_dialogueWavyEffect == null)
            {
                InstallDialogueWavyEffect();
            }
            _dialogueWavyEffect?.SetRanges(parsedText.WavyRanges);

            int totalCharacters = dialogueText.textInfo.characterCount;
            float printDuration = totalCharacters * 0.02f;

            _textPrint = DOTween.To(() => dialogueText.maxVisibleCharacters, x => dialogueText.maxVisibleCharacters = x, totalCharacters, printDuration)
                .SetEase(Ease.Linear) 
                .OnComplete(() => 
                {
                    if (currentNode.Choices.Count > 0)
                    {
                        BuildChoiceNode(currentNode);
                    }

                    var choiceButtonContainerLayout = choiceButtonContainer.GetComponent<HorizontalLayoutGroup>();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(choiceButtonContainerLayout.GetComponent<RectTransform>());
                });
        }
        
        // null check handled in ExecuteNodeAction
        ExecuteNodeAction(currentNode.Action);

        if (string.IsNullOrEmpty(currentNode.DialogueText) && currentNode.Choices.Count == 0)
        {
            if (!string.IsNullOrEmpty(currentNode.NextNodeID))
            {
                ShowNode(currentNode.NextNodeID);
            }
            else
            {
                EndDialogue();
            }
            return;
        }
        
    }

    /// <summary>
    /// This method builds the choice buttons for the current node's choices.
    /// This should only be called within <see cref="ShowNode(string)"/> when the current node has choices,
    /// unless this function is being utilized for a similar purpose
    /// </summary>
    /// <param name="currentNode"></param>
    private void BuildChoiceNode(RuntimeDialogueNode currentNode)
    {
        foreach (var choice in currentNode.Choices)
        {
            var choiceData = choice;
            var button = Instantiate(choiceButtonPrefab, choiceButtonContainer);

            TextMeshProUGUI buttonText = button.GetComponentInChildren<TextMeshProUGUI>();

            if (buttonText != null)
            {
                var parsedChoiceText = DialogueTextParser.Parse(choiceData.ChoiceText);
                buttonText.text = parsedChoiceText.RichText;
                var choiceWavy = buttonText.GetComponent<WavyTextEffect>();
                if (choiceWavy == null)
                {
                    choiceWavy = buttonText.gameObject.AddComponent<WavyTextEffect>();
                }
                choiceWavy.SetRanges(parsedChoiceText.WavyRanges);
            }

            if (button != null)
            {
                button.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrEmpty(choiceData.DestinationNodeID))
                    {
                        ShowNode(choiceData.DestinationNodeID);
                    }
                    else
                    {
                        EndDialogue();
                    }
                });
            }
        }
    }
    #endregion

    private void ExecuteNodeAction(ActionData actionData)
    {
        if (actionData == null)
        {
            return;
        }

        switch (actionData.Action)
        {
            case ActionNodeType.ShowDialouge:
                GameEvents.RequestShowDialogueUI();
                break;
            case ActionNodeType.HideDialouge:
                GameEvents.RequestHideDialogueUI();
                break;
            case ActionNodeType.SpawnLatestAssignment:
                GameEvents.RequestLatestAssignmentFolderSpawn();
                break;
            case ActionNodeType.ChangeStartMenuState:
                GameEvents.StartMenuStateChanged(actionData.startMenuState);
                break;
            case ActionNodeType.ChangeDialogueBoxPosition:
                GameEvents.RequestDialogueBoxMove(actionData.dialogueBoxPosition);
                break;
            default:
                break;
        }
    }

    #region dialogue lifecycle

    public void EndDialogue()
    {
        dialogueUIPrefab.SetActive(false);
        currentNode = null;
        _hasStoredState = false;

        foreach (Transform child in choiceButtonContainer)
        {
            Destroy(child.gameObject);
        }

        GameEvents.GlobalStateChanged(_stateBeforeDialogue);
        ClearCharacterSprites();
        if (environmentBackgroundController != null)
        {
            environmentBackgroundController.ResetBackground();
        }
    }
    #endregion

    #region character presentation

    private void UpdateCharacterSprite(RuntimeDialogueNode node)
    {
        if (node.Speaker == null)
        {
            Debug.LogWarning($"[DialogueManager] Node '{node.NodeID}' has no DialogueCharacter speaker, so no full-body actor will be instantiated.");
            return;
        }

        EnsureCharacterContainer();

        if (characterSpritePrefab == null)
        {
            Debug.LogError("[DialogueManager] Character Sprite Prefab is not assigned. Assign the CharacterSpriteActor component from DialogueCharacterSprite.prefab.");
            return;
        }

        if (_characterActors.TryGetValue(node.Speaker, out var existingActor))
        {
            UpdateCharacterFeeling(existingActor, node.Speaker, node.Feeling);
            return;
        }

        SpawnCharacterActor(node.Speaker, node.Feeling);
    }

    private void UpdateCharacterFeeling(CharacterSpriteActor actor, DialogueCharacter character, CharacterFeeling feeling)
    {
        Debug.Log($"[DialogueManager] Updating character '{character.CharacterName}' to feeling: {feeling}");
        actor.SetFeeling(feeling);
    }

    private void SpawnCharacterActor(DialogueCharacter character, CharacterFeeling feeling)
    {
        ShiftExistingCharacterSprites();

        var actor = Instantiate(characterSpritePrefab, characterContainer);
        actor.name = $"DialogueCharacter_{character.CharacterName}";
        
        actor.transform.localPosition = Vector3.zero;
        actor.transform.localScale = Vector3.one * characterScale;
        actor.SetCharacter(character, feeling);
        if (actor.CurrentSprite == null)
        {
            Debug.LogWarning($"[DialogueManager] Character '{character.CharacterName}' has no full-body actor sprite for feeling {feeling}. Assign Actor Default Sprite or Actor Feeling Sprites on the DialogueCharacter asset.");
        }
        actor.FadeIn();

        _characterActors.Add(character, actor);
        _characterActorOrder.Add(actor);
    }

    /// <summary>
    /// This method creates a container for newly
    /// </summary>
    private void EnsureCharacterContainer()
    {
        if (characterContainer != null)
        {
            return;
        }

        var camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("[DialogueManager] No Main Camera found. Assign Character Container manually or tag the dialogue camera as MainCamera.");
            return;
        }

        var containerObject = new GameObject("DialogueCharacterActors");
        characterContainer = containerObject.transform;

        const float actorDepth = 5f;
        characterContainer.position = camera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, actorDepth));
        characterContainer.rotation = camera.transform.rotation;
    }

    private void ShiftExistingCharacterSprites()
    {
        foreach (var actor in _characterActorOrder)
        {
            var targetPosition = actor.transform.localPosition + Vector3.right * characterSpacing;
            actor.transform.DOLocalMove(targetPosition, defaultTweenDuration)
                .SetEase(Ease.OutSine);
        }
    }

    private void ClearCharacterSprites()
    {
        foreach (var actor in _characterActorOrder.ToList())
        {
            if (actor != null)
            {
                actor.FadeOutAndDestroy();
            }
        }

        _characterActors.Clear();
        _characterActorOrder.Clear();
    }
    #endregion

    #region state

    private void TrackState(GlobalStateType newState)
    {
        if (newState != GlobalStateType.Dialogue)
        {
            _stateBeforeDialogue = newState;
        }
    }
    #endregion
}
