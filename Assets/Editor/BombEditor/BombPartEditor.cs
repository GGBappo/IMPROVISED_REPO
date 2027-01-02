using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary> One inspector for every part type, including ones written later. </summary>
[CustomEditor(typeof(BombPart), true)]
[CanEditMultipleObjects]
public class BombPartEditor : Editor
{
    // Fields every part has. Anything else belongs to the specific part type and is shown first.
    private static readonly string[] Shared =
    {
        "m_Script", "fragment", "compatibleItems", "interactByClick", "selfLocked", "lockAnim",
        "highlightable", "highlight", "sendStrikeOnWrongItem", "onPartSolved", "onPartUnlocked", "onPartWrongItem"
    };

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        BombPart part = (BombPart)target;

        BombEditorUI.Header(ObjectNames.NicifyVariableName(part.GetType().Name), Describe(part),
            Application.isPlaying ? BombEditorUI.State(part) : "Edit",
            Application.isPlaying ? BombEditorUI.StateColor(part) : BombEditorUI.Locked);

        if (targets.Length == 1) BombEditorUI.Problems(Problems(part));
        if (Application.isPlaying) TestButtons(part);

        DrawOwnFields(part);

        if (BombEditorUI.Section("How the player uses it", true))
        {
            BombEditorUI.Fields(serializedObject, "interactByClick");
            if (!serializedObject.FindProperty("interactByClick").boolValue)
                BombEditorUI.Fields(serializedObject, "compatibleItems");
            BombEditorUI.Fields(serializedObject, "sendStrikeOnWrongItem");
        }

        if (BombEditorUI.Section("Group and locking", true))
        {
            BombEditorUI.Fields(serializedObject, "fragment", "selfLocked", "lockAnim");
        }

        if (BombEditorUI.Section("Highlight", false))
        {
            BombEditorUI.Fields(serializedObject, "highlightable");
            if (serializedObject.FindProperty("highlightable").boolValue)
                BombEditorUI.Fields(serializedObject, "highlight");
        }

        if (BombEditorUI.Section("Events", false))
        {
            BombEditorUI.Fields(serializedObject, "onPartSolved", "onPartUnlocked", "onPartWrongItem");
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawOwnFields(BombPart part)
    {
        // Code Entry shows only the fields for the chosen mode.
        var hidden = new List<string>(Shared);
        if (part is CodeEntryPart entry)
        {
            hidden.AddRange(entry.Mode == CodeEntryMode.Keypad
                ? new[] { "symbols", "symbolCode" }
                : new[] { "requiredCode", "codeSource", "codeDisplay", "maxCodeLength" });
        }

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        bool any = false;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (hidden.Contains(property.name)) continue;
            if (!any) EditorGUILayout.Space(4);
            any = true;
            EditorGUILayout.PropertyField(property, true);
        }
    }

    private static string Describe(BombPart part)
    {
        string how;
        if (part.interactByClick) how = "Click it";
        else if (part.compatibleItems == null || part.compatibleItems.Length == 0) how = "Nothing works on it yet";
        else how = "Use an item that can " + string.Join(" or ", part.compatibleItems);

        string goal;
        switch (part)
        {
            case WirePart wire: goal = $" on a wire. Solved after {wire.wiresToCut} cut(s){(wire.InOrder ? ", in order" : "")}."; break;
            case SymbolPuzzlePart _: goal = " on the symbols until the colours match."; break;
            case CodeEntryPart code: goal = code.Mode == CodeEntryMode.Keypad ? ", type the code, press Enter." : " on the symbols until they match."; break;
            case RevealPart _: goal = " to reveal what's hidden."; break;
            default: goal = " and it is solved."; break;
        }
        return how + goal + (part.selfLocked ? " Stays locked until something unlocks it." : "");
    }

    private static List<string> Problems(BombPart part)
    {
        var problems = new List<string>();
        var so = new SerializedObject(part);
        bool asset = !part.gameObject.scene.IsValid();

        if (!part.interactByClick && (part.compatibleItems == null || part.compatibleItems.Length == 0))
            problems.Add("No item works on this part. Add an action or tick 'Interact By Click'.");
        if (so.FindProperty("highlightable").boolValue && part.highlight == null)
            problems.Add("Highlightable is ticked but there is no highlight object.");
        if (part is WirePart wire && (wire.Wires == null || wire.wiresToCut < 1 || wire.wiresToCut > wire.Wires.Count(w => w != null && !w.dontCut)))
            problems.Add("'Wires To Cut' must be between 1 and the number of wires that are safe to cut.");
        if (part is SymbolPuzzlePart puzzle && (puzzle.Symbols == null || puzzle.Code == null || puzzle.Symbols.Length != puzzle.Code.Length))
            problems.Add("The code needs exactly one number per symbol.");

        if (asset) return problems;   // group membership is only meaningful on a placed bomb

        var groups = part.transform.root.GetComponentsInChildren<BombFragmentManager>(true);
        bool listed = groups.Any(g => g.Parts != null && g.Parts.Contains(part));
        if (groups.Length > 0 && !listed && (part.Fragment == null || part.Fragment.Parts.Length > 0))
            problems.Add("Not in any group's Parts list, so it never unlocks.");
        return problems;
    }

    private void TestButtons(BombPart part)
    {
        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(!part.isLocked || part.isSolved))
            if (GUILayout.Button("Unlock")) part.Unlock();
        using (new EditorGUI.DisabledScope(part.isLocked))
            if (GUILayout.Button("Lock")) part.SilentLock();
        using (new EditorGUI.DisabledScope(part.isSolved))
            if (GUILayout.Button("Solve")) part.ForceSolve();
        EditorGUILayout.EndHorizontal();
    }
}
