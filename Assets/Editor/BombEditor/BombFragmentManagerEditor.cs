using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary> Inspector for a group and for the core. </summary>
[CustomEditor(typeof(BombFragmentManager), true)]
public class BombFragmentManagerEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var group = (BombFragmentManager)target;
        bool core = group is CoreManager;
        var parts = (group.Parts ?? new BombPart[0]).Where(p => p != null).ToArray();
        bool auto = serializedObject.FindProperty("autoWire").boolValue;
        if (parts.Length == 0 && auto) parts = group.GetComponentsInChildren<BombPart>(true);   // what play mode will use
        int required = serializedObject.FindProperty("autoCountParts").boolValue ? parts.Length : serializedObject.FindProperty("toSolveParts").intValue;

        string summary = (core ? "The final group. " : "") + $"Solved when {required} of {parts.Length} part(s) are solved.";
        BombEditorUI.Header(core ? "Core" : "Group", summary,
            Application.isPlaying ? $"{group.SolvedCount}/{required}" : "Edit",
            group.IsSolved ? BombEditorUI.Solved : BombEditorUI.Locked);

        var problems = new List<string>();
        if (parts.Length == 0) problems.Add("This group has no parts.");
        if (required > parts.Length) problems.Add("It needs more solved parts than it has, so it can never finish.");
        if (required < 1 && parts.Length > 0) problems.Add("'To Solve Parts' is 0: the group finishes on the first solved part.");
        var silent = auto ? new string[0] : parts.Where(p => !BombWiring.Calls(p.onPartSolved, group, "OnPartSolved")).Select(p => p.name).ToArray();
        if (parts.Length > 0 && silent.Length == parts.Length) problems.Add("No part reports to this group. Tick 'Auto Wire'.");
        BombEditorUI.Problems(problems);
        if (silent.Length > 0 && silent.Length < parts.Length)
            EditorGUILayout.HelpBox($"Helpers that don't count towards this group: {string.Join(", ", silent)}.", MessageType.None);

        BombEditorUI.Fields(serializedObject, "bomb", "autoWire", "parts", "autoCountParts");
        if (!serializedObject.FindProperty("autoCountParts").boolValue)
            BombEditorUI.Fields(serializedObject, "toSolveParts");
        BombEditorUI.Fields(serializedObject, "unlockNext");
        if (core) BombEditorUI.Fields(serializedObject, "anim");

        if (!Application.isPlaying && GUILayout.Button("Fill Parts from children"))
        {
            SerializedProperty list = serializedObject.FindProperty("parts");
            var children = group.GetComponentsInChildren<BombPart>(true);
            list.arraySize = children.Length;
            for (int i = 0; i < children.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = children[i];
        }

        if (parts.Length > 0 && BombEditorUI.Section("Parts at a glance", true))
        {
            foreach (BombPart part in parts)
                BombEditorUI.Row(part, $"{part.name}  ({ObjectNames.NicifyVariableName(part.GetType().Name)})",
                    BombEditorUI.State(part), BombEditorUI.StateColor(part));
        }

        if (BombEditorUI.Section("Events and lock", false))
            BombEditorUI.Fields(serializedObject, "onFragmentSolved", "onFragmentUnlocked", "lockAnim");

        if (Application.isPlaying && GUILayout.Button("Unlock this group")) group.Unlock();

        serializedObject.ApplyModifiedProperties();
    }
}
