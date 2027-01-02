using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary> The whole bomb on one screen. </summary>
[CustomEditor(typeof(BombManager))]
public class BombManagerEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var bomb = (BombManager)target;
        bool auto = serializedObject.FindProperty("autoSetup").boolValue;
        var groups = (bomb.fragments ?? new BombFragmentManager[0]).Where(f => f != null).ToArray();
        if (groups.Length == 0 && auto) groups = bomb.GetComponentsInChildren<BombFragmentManager>(true);

        int normal = groups.Count(g => !(g is CoreManager));
        bool hasCore = bomb.core != null || groups.Any(g => g is CoreManager);
        int parts = groups.Union(bomb.core != null ? new BombFragmentManager[] { bomb.core } : new BombFragmentManager[0]).Sum(g => g.Parts.Length);
        BombEditorUI.Header("Bomb", $"{normal} group(s), {(hasCore ? "a core" : "no core")}, {parts} part(s).",
            Application.isPlaying ? bomb.currentState.ToString() : "Edit",
            bomb.currentState == BombManager.BombState.Defused ? BombEditorUI.Solved :
            bomb.currentState == BombManager.BombState.Exploded ? BombEditorUI.Bad : BombEditorUI.Locked);

        var problems = new List<string>();
        if (groups.Length == 0) problems.Add("No groups yet. Add a child with a Fragment component.");
        if (!auto && (bomb.baseUnlock == null || bomb.baseUnlock.Length == 0)) problems.Add("Nothing is unlocked at the start.");
        if (!auto && bomb.core == null) problems.Add("No core assigned.");
        BombEditorUI.Problems(problems);

        if (!auto) CoreProgressNote(bomb, groups);

        BombEditorUI.Fields(serializedObject, "autoSetup", "fragments", "baseUnlock", "core");
        if (!auto) BombEditorUI.Fields(serializedObject, "totalFragments");

        if (groups.Length > 0 && BombEditorUI.Section("Groups at a glance", true))
        {
            foreach (BombFragmentManager group in groups)
                BombEditorUI.Row(group, group.name, Application.isPlaying ? $"{group.SolvedCount}/{group.RequiredCount}" : $"{group.Parts.Length} part(s)",
                    group.IsSolved ? BombEditorUI.Solved : BombEditorUI.Locked);
        }

        serializedObject.ApplyModifiedProperties();
    }

    /// <summary> Says what opens the core, counting only the groups that actually report to this bomb. </summary>
    private static void CoreProgressNote(BombManager bomb, BombFragmentManager[] groups)
    {
        var normal = groups.Where(g => !(g is CoreManager)).ToArray();
        var reporting = normal.Where(g => BombWiring.Calls(g.onFragmentSolved, bomb, nameof(BombManager.OnFragmentSolved))).ToArray();
        int needed = bomb.totalFragments;

        if (needed > reporting.Length)
        {
            EditorGUILayout.HelpBox($"The core needs {needed} solved groups but only {reporting.Length} report to the bomb, so it can never open. "
                + "Tick 'Auto Setup' or add OnFragmentSolved to their events.", MessageType.Warning);
            return;
        }

        string note = needed < reporting.Length
            ? $"The core opens after any {needed} of these {reporting.Length} groups: {string.Join(", ", reporting.Select(g => g.name))}."
            : $"The core opens when all of these are solved: {string.Join(", ", reporting.Select(g => g.name))}.";
        var others = normal.Except(reporting).Select(g => g.name).ToArray();
        if (others.Length > 0) note += $"\nNot counted: {string.Join(", ", others)}.";
        EditorGUILayout.HelpBox(note, MessageType.None);
    }
}
