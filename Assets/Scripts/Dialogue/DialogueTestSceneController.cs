using System;
using UnityEngine;

public class DialogueTestSceneController : MonoBehaviour
{
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private float dialogueUiScale = 1f;
    // Keep the test UI aligned with the production bootstrapper dimensions.
    [SerializeField] private Vector2 dialogueBoxSize = new Vector2(1500f, 300f);
    [SerializeField] private Vector2 choiceButtonSize = new Vector2(222.5f, 80f);
    [SerializeField] private DialogueCharacter testCharacter;
    [SerializeField] private Sprite testEnvironmentBackground;

    [SerializeField] private RuntimeDialogueGraph _testGraph;
    private UnityEngine.UI.Button _testChoiceButton;

    private void Start()
    {
        if (dialogueManager == null)
        {
            dialogueManager = FindFirstObjectByType<DialogueManager>();
        }

        if (dialogueManager == null)
        {
            Debug.LogError("[DialogueTestScene] Could not find a DialogueManager.");
            enabled = false;
            return;
        }

        PrepareChoiceButtonPrefab();
        ResizeDialogueUi();
        _testGraph = _testGraph != null ? _testGraph : CreateTestGraph();
        dialogueManager.StartDialogue(_testGraph, _testGraph.EntryNodeID);
    }

    private void OnDestroy()
    {
        if (_testGraph != null)
        {
            Destroy(_testGraph);
        }

        if (_testChoiceButton != null)
        {
            Destroy(_testChoiceButton.gameObject);
        }
    }

    private void PrepareChoiceButtonPrefab()
    {
        if (dialogueManager.choiceButtonPrefab == null)
        {
            Debug.LogError("[DialogueTestScene] Could not find the choice button prefab.");
            enabled = false;
            return;
        }

        _testChoiceButton = Instantiate(dialogueManager.choiceButtonPrefab);
        _testChoiceButton.name = "DialogueTestChoiceButtonTemplate";
        _testChoiceButton.gameObject.SetActive(true);
        _testChoiceButton.gameObject.hideFlags = HideFlags.HideAndDontSave;
        dialogueManager.choiceButtonPrefab = _testChoiceButton;
    }

    private void ResizeDialogueUi()
    {
        if (dialogueManager.dialogueUIPrefab != null)
        {
            dialogueManager.dialogueUIPrefab.transform.localScale = Vector3.one * dialogueUiScale;
        }

        if (dialogueManager.dialogueBox != null)
        {
            dialogueManager.dialogueBox.rectTransform.sizeDelta = dialogueBoxSize;
        }

        if (dialogueManager.choiceButtonContainer != null)
        {
            var layout = dialogueManager.choiceButtonContainer.GetComponent<UnityEngine.UI.HorizontalOrVerticalLayoutGroup>();
            if (layout != null)
            {
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
            }
        }

        if (dialogueManager.choiceButtonPrefab != null)
        {
            var buttonRect = dialogueManager.choiceButtonPrefab.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(0f, 1f);
            buttonRect.sizeDelta = choiceButtonSize;

            var contentSizeFitter = dialogueManager.choiceButtonPrefab.GetComponent<UnityEngine.UI.ContentSizeFitter>();
            if (contentSizeFitter != null)
            {
                contentSizeFitter.enabled = false;
            }

            var layoutElement = dialogueManager.choiceButtonPrefab.GetComponent<UnityEngine.UI.LayoutElement>();
            if (layoutElement != null)
            {
                layoutElement.preferredWidth = choiceButtonSize.x;
                layoutElement.preferredHeight = choiceButtonSize.y;
            }
        }
    }

    private RuntimeDialogueGraph CreateTestGraph()
    {
        var graph = ScriptableObject.CreateInstance<RuntimeDialogueGraph>();
        var environment = new RuntimeDialogueNode
        {
            NodeID = "environment",
            IsEnvironmentSetting = true,
            EnvironmentBackground = testEnvironmentBackground,
            Choices = new System.Collections.Generic.List<ChoiceData>()
        };
        var opening = CreateNode("opening", "Test Character", "This is [b]bold[/b], [i]italic[/i], [ul]underlined[/ul], [st]struck[/st], [clr, blue]blue[/clr], [clr, #bfa042]gold[/clr], and [wvy, 0.5]wavy nested [b]and bold[/b][/wvy].");
        var choices = CreateNode("choices", "Test Character", "Choose an option to test generated choice buttons.");
        var leftChoice = CreateNode("left-choice", "Test Character", "You selected the first choice.");
        var rightChoice = CreateNode("right-choice", "Test Character", "You selected the second choice.");
        var boxUp = CreateNode("box-up", "Test Character", "This line is shown with the dialogue box moved up.");
        var ending = CreateNode("ending", "Test Character", "The test dialogue has ended.");

        environment.NextNodeID = opening.NodeID;
        opening.NextNodeID = choices.NodeID;
        choices.Choices.Add(new ChoiceData
        {
            ChoiceText = "First choice",
            DestinationNodeID = leftChoice.NodeID
        });
        choices.Choices.Add(new ChoiceData
        {
            ChoiceText = "Second choice",
            DestinationNodeID = rightChoice.NodeID
        });
        leftChoice.NextNodeID = boxUp.NodeID;
        rightChoice.NextNodeID = boxUp.NodeID;
        boxUp.Action = new ActionData
        {
            Action = ActionNodeType.ChangeDialogueBoxPosition,
            dialogueBoxPosition = DialogueBoxPosition.Up
        };
        boxUp.NextNodeID = ending.NodeID;

        graph.EntryNodeID = environment.NodeID;
        graph.AllNodes.Add(environment);
        graph.AllNodes.Add(opening);
        graph.AllNodes.Add(choices);
        graph.AllNodes.Add(leftChoice);
        graph.AllNodes.Add(rightChoice);
        graph.AllNodes.Add(boxUp);
        graph.AllNodes.Add(ending);
        return graph;
    }

    private RuntimeDialogueNode CreateNode(string id, string speaker, string text)
    {
        return new RuntimeDialogueNode
        {
            NodeID = id,
            Speaker = testCharacter,
            Feeling = CharacterFeeling.Neutral,
            SpeakerName = speaker,
            DialogueText = text,
            Choices = new System.Collections.Generic.List<ChoiceData>()
        };
    }

    private void OnGUI()
    {
        const float panelWidth = 250f;
        const float margin = 16f;
        var panelStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = 16,
            padding = new RectOffset(12, 12, 12, 12)
        };

        GUILayout.BeginArea(new Rect(margin, margin, panelWidth, Screen.height - margin * 2), panelStyle);
        GUILayout.Label("Dialogue test controls");

        if (GUILayout.Button("Restart test dialogue", GUILayout.Height(36)))
        {
            dialogueManager.StartDialogue(_testGraph, _testGraph.EntryNodeID);
        }

        if (GUILayout.Button("Move dialogue box: default", GUILayout.Height(32)))
        {
            dialogueManager.MoveDialogueBoxPosition(DialogueBoxPosition.Default);
        }

        if (GUILayout.Button("Move dialogue box: up", GUILayout.Height(32)))
        {
            dialogueManager.MoveDialogueBoxPosition(DialogueBoxPosition.Up);
        }

        if (GUILayout.Button("Show dialogue UI", GUILayout.Height(32)))
        {
            GameEvents.RequestShowDialogueUI();
        }

        if (GUILayout.Button("Hide dialogue UI", GUILayout.Height(32)))
        {
            GameEvents.RequestHideDialogueUI();
        }

        if (GUILayout.Button("Set test background", GUILayout.Height(32)))
        {
            dialogueManager.environmentBackgroundController?.SetBackground(testEnvironmentBackground);
        }

        if (GUILayout.Button("Reset test background", GUILayout.Height(32)))
        {
            dialogueManager.environmentBackgroundController?.ResetBackground();
        }

        GUILayout.Space(16);
        GUILayout.Label("Future presentation tests:");
        GUI.enabled = false;
        GUILayout.Button("Character positions");
        GUILayout.Button("Multiple speaking characters");
        GUILayout.Button("Speaker changes");
        GUILayout.Button("Feeling / sprite changes");
        GUI.enabled = true;
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(Screen.width - panelWidth - margin, margin, panelWidth, Screen.height - margin * 2), panelStyle);
        GUILayout.Label("Current test coverage");
        GUILayout.Label("• Typewriter text");
        GUILayout.Label("• Choice button creation");
        GUILayout.Label("• Dialogue box movement");
        GUILayout.Label("• Dialogue UI visibility");
        GUILayout.Space(16);
        GUILayout.Label("UI is scaled automatically by the test controller.");
        GUILayout.EndArea();
    }
}
