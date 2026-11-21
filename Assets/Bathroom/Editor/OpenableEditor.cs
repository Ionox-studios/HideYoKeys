using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Openable))]
internal sealed class OpenableEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var openable = (Openable)target;
        if (Application.IsPlaying(openable)
            || EditorUtility.IsPersistent(openable)
            || !openable.TryGetComponent(out DrawerContents drawer)
            || !openable.TryGetComponent(out OpenVisuals visuals))
        {
            DrawDefaultInspector();
            return;
        }

        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

        SerializedProperty isOpen = serializedObject.FindProperty("isOpen");
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(isOpen);
        if (EditorGUI.EndChangeCheck())
        {
            const string undoName = "Set Drawer Open";
            bool open = isOpen.boolValue;
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            serializedObject.ApplyModifiedProperties();

            if (open)
                ApplyVisuals(visuals, true, undoName);

            drawer.SetOpenInEditor(open, undoName);

            if (!open)
                ApplyVisuals(visuals, false, undoName);

            Undo.SetCurrentGroupName(undoName);
            Undo.CollapseUndoOperations(undoGroup);
        }

        if (!isOpen.boolValue)
            EditorGUILayout.LabelField("Starting Items", drawer.StartingItemCount.ToString());

        EditorGUILayout.PropertyField(serializedObject.FindProperty("onOpenChanged"));
        serializedObject.ApplyModifiedProperties();
    }

    private static void ApplyVisuals(OpenVisuals visuals, bool open, string undoName)
    {
        var settings = new SerializedObject(visuals);
        SetActive(settings.FindProperty("closedVisual").objectReferenceValue as GameObject, !open, undoName);
        SetActive(settings.FindProperty("openVisual").objectReferenceValue as GameObject, open, undoName);
    }

    private static void SetActive(GameObject visual, bool active, string undoName)
    {
        if (visual == null || visual.activeSelf == active)
            return;

        Undo.RecordObject(visual, undoName);
        visual.SetActive(active);
        PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
    }
}
