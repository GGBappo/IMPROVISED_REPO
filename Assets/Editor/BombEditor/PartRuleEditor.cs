using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary> Reads a rule back as a sentence. </summary>
[CustomEditor(typeof(PartRule))]
public class PartRuleEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var rule = (PartRule)target;
        string Names(System.Collections.Generic.IEnumerable<BombPart> list) =>
            list.Any(p => p != null) ? string.Join(", ", list.Where(p => p != null).Select(p => p.name)) : "(nothing)";

        string when = rule.Condition == RuleCondition.AllSolved ? "all of" : rule.Condition == RuleCondition.AnySolved ? "any of" : $"at least {rule.Required} of";
        string then = rule.Action == RuleAction.Nothing ? "run the event" : $"{rule.Action.ToString().ToLower()} {Names(rule.Targets)}";
        BombEditorUI.Header("Part Rule", $"When {when} [{Names(rule.Watched)}] is solved, {then}.",
            Application.isPlaying ? $"{rule.SolvedCount}/{rule.Required}" : "Edit",
            rule.IsMet ? BombEditorUI.Solved : BombEditorUI.Locked);

        if (!rule.Watched.Any(p => p != null)) EditorGUILayout.HelpBox("It watches nothing, so it never fires.", MessageType.Warning);
        if (rule.Required > rule.Watched.Count(p => p != null)) EditorGUILayout.HelpBox("It needs more parts than it watches.", MessageType.Warning);
        if (rule.Watched.Intersect(rule.Targets).Any(p => p != null)) EditorGUILayout.HelpBox("A part is both watched and changed by this rule.", MessageType.Warning);

        BombEditorUI.Fields(serializedObject, "condition");
        if (rule.Condition == RuleCondition.AtLeast) BombEditorUI.Fields(serializedObject, "count");
        BombEditorUI.Fields(serializedObject, "whenSolved", "action", "targets", "onRuleMet");

        serializedObject.ApplyModifiedProperties();
    }
}
