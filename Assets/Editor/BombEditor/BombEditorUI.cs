using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary> The look shared by all bomb inspectors: a plain-English header, problems, then sections. </summary>
public static class BombEditorUI
{
    public static readonly Color Locked = new Color(.55f, .55f, .58f);
    public static readonly Color Open = new Color(.95f, .68f, .15f);
    public static readonly Color Solved = new Color(.25f, .7f, .35f);
    public static readonly Color Bad = new Color(.85f, .3f, .25f);

    public static void Header(string title, string summary, string state, Color color)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label(title, EditorStyles.boldLabel);
        GUILayout.FlexibleSpace();
        Chip(state, color);
        EditorGUILayout.EndHorizontal();
        GUILayout.Label(summary, EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndVertical();
    }

    public static void Chip(string text, Color color)
    {
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = color;
        GUILayout.Label(text, EditorStyles.miniButton, GUILayout.Width(70));
        GUI.backgroundColor = old;
    }

    public static void Problems(List<string> problems)
    {
        foreach (string problem in problems) EditorGUILayout.HelpBox(problem, MessageType.Warning);
    }

    /// <summary> A foldout that remembers whether you left it open. </summary>
    public static bool Section(string title, bool openByDefault)
    {
        string key = "Improv.Bomb.Section." + title;
        bool open = SessionState.GetBool(key, openByDefault);
        EditorGUILayout.Space(4);
        bool now = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
        if (now != open) SessionState.SetBool(key, now);
        return now;
    }

    public static void Fields(SerializedObject so, params string[] names)
    {
        foreach (string name in names)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property != null) EditorGUILayout.PropertyField(property, true);
        }
    }

    /// <summary> A clickable row naming another object, with its state. </summary>
    public static void Row(Object target, string label, string state, Color color)
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(label, EditorStyles.linkLabel) && target != null)
        {
            EditorGUIUtility.PingObject(target);
        }
        GUILayout.FlexibleSpace();
        Chip(state, color);
        EditorGUILayout.EndHorizontal();
    }

    public static string State(BombPart part) => part.isSolved ? "Solved" : part.isLocked ? "Locked" : "Open";
    public static Color StateColor(BombPart part) => part.isSolved ? Solved : part.isLocked ? Locked : Open;
}
