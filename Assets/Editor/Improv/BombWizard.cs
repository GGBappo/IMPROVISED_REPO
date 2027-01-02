using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One click = a working, empty bomb prefab: the bomb, its groups and core.
/// Drop part prefabs under the group objects; everything else wires itself.
/// </summary>
public class BombWizard : EditorWindow
{
    private string bombName = "NewBomb";
    private int fragmentCount = 3;
    private int partsPerFragment = 3;
    private bool includeCore = true;
    private bool chainFragments = true;
    private bool runValidator = true;

    [MenuItem("Improv/Bomb Wizard...")]
    public static void Open()
    {
        GetWindow<BombWizard>("Bomb Wizard");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Improv Bomb Wizard", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Creates a bomb with groups and a core. Then drag part prefabs UNDER the group objects (into a PartSlot or directly).", MessageType.None);

        bombName = EditorGUILayout.TextField("Bomb name", bombName);
        fragmentCount = Mathf.Max(1, EditorGUILayout.IntField("Fragments", fragmentCount));
        partsPerFragment = Mathf.Max(0, EditorGUILayout.IntField("Part slots per fragment", partsPerFragment));
        includeCore = EditorGUILayout.Toggle("Include core", includeCore);
        chainFragments = EditorGUILayout.Toggle("Chain fragment unlocks", chainFragments);
        runValidator = EditorGUILayout.Toggle("Run validator after creation", runValidator);

        EditorGUILayout.Space(8);

        if (GUILayout.Button("Create Bomb Prefab", GUILayout.Height(28)))
        {
            Create();
        }
    }

    private void Create()
    {
        if (string.IsNullOrWhiteSpace(bombName))
        {
            ShowNotification(new GUIContent("Name the bomb first"));
            return;
        }

        // --- Root ---
        GameObject root = new GameObject(bombName);
        BombManager manager = root.AddComponent<BombManager>();

        GameObject container = new GameObject("Fragments");
        container.transform.SetParent(root.transform, false);

        int total = fragmentCount + (includeCore ? 1 : 0);
        BombFragmentManager[] fragments = new BombFragmentManager[total];

        // --- Fragments ---
        for (int i = 0; i < fragmentCount; i++)
        {
            GameObject fragGO = new GameObject($"Fragment_{i}");
            fragGO.transform.SetParent(container.transform, false);
            BombFragmentManager fragment = fragGO.AddComponent<BombFragmentManager>();
            fragments[i] = fragment;

            ConfigureFragment(fragment, manager);
            CreatePartSlots(fragGO, partsPerFragment);

        }

        // --- Core ---
        if (includeCore)
        {
            GameObject coreGO = new GameObject("Core");
            coreGO.transform.SetParent(root.transform, false);
            CoreManager core = coreGO.AddComponent<CoreManager>();
            fragments[total - 1] = core;

            ConfigureFragment(core, manager);
            manager.core = core;
        }

        // --- Chain: each group unlocks the next ---
        if (chainFragments)
        {
            for (int i = 0; i + 1 < fragmentCount; i++)
            {
                SerializedObject so = new SerializedObject(fragments[i]);
                SerializedProperty next = so.FindProperty("unlockNext");
                next.arraySize = 1;
                next.GetArrayElementAtIndex(0).objectReferenceValue = fragments[i + 1];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // --- Manager: autoSetup counts the groups and listens to them at runtime ---
        manager.fragments = fragments;
        manager.baseUnlock = chainFragments ? new[] { fragments[0] } : fragments.Take(fragmentCount).ToArray();
        manager.totalFragments = fragmentCount; // core not counted

        // --- Save ---
        string folder = "Assets/Prefabs/Bomb Prefabs";
        if (!AssetDatabase.IsValidFolder(folder)) folder = "Assets";
        string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{bombName}.prefab");

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        DestroyImmediate(root);

        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        Debug.Log($"[BombWizard] Created wired bomb skeleton at {path}. Drop part prefabs under each group, then run Improv/Validate All Bombs.");

        if (runValidator) BombStructureValidator.ValidateAll();
    }

    private void ConfigureFragment(BombFragmentManager fragment, BombManager manager)
    {
        // private serialized fields -> SerializedObject
        SerializedObject so = new SerializedObject(fragment);
        so.FindProperty("bomb").objectReferenceValue = manager;
        so.FindProperty("autoCountParts").boolValue = true; // never hand-count parts again
        so.FindProperty("autoWire").boolValue = true;
        so.FindProperty("parts").arraySize = 0; // filled from the children
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private void CreatePartSlots(GameObject fragmentGO, int count)
    {
        for (int p = 0; p < count; p++)
        {
            GameObject slot = new GameObject($"PartSlot_{p}");
            slot.transform.SetParent(fragmentGO.transform, false);
        }
    }
}
