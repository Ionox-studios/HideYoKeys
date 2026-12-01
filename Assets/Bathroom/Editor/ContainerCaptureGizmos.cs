using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
internal static class ContainerCaptureGizmos
{
    private const string MenuPath = "Tools/Show Container Capture Zones";
    private const string PreferenceKey = "HideYoKeys.ShowContainerCaptureZones";

    private static bool showAll = EditorPrefs.GetBool(PreferenceKey);

    static ContainerCaptureGizmos()
    {
        SceneView.duringSceneGui += DrawCaptureZones;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        showAll = !showAll;
        EditorPrefs.SetBool(PreferenceKey, showAll);
        SceneView.RepaintAll();
    }

    [MenuItem(MenuPath, true)]
    private static bool UpdateMenu()
    {
        Menu.SetChecked(MenuPath, showAll);
        return true;
    }

    private static void DrawCaptureZones(SceneView sceneView)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        StageHandle stage = StageUtility.GetCurrentStageHandle();
        CompareFunction previousDepthTest = Handles.zTest;
        Handles.zTest = CompareFunction.Always;
        try
        {
            if (showAll)
            {
                foreach (ContainerContents container in stage.FindComponentsOfType<ContainerContents>())
                    container.DrawCaptureOutline();
                foreach (DrawerContents drawer in stage.FindComponentsOfType<DrawerContents>())
                    drawer.DrawCaptureOutline();
                return;
            }

            if (!sceneView.drawGizmos)
                return;

            foreach (GameObject selected in Selection.gameObjects)
            {
                if (!stage.Contains(selected))
                    continue;
                if (selected.TryGetComponent(out ContainerContents container))
                    container.DrawCaptureOutline();
                if (selected.TryGetComponent(out DrawerContents drawer))
                    drawer.DrawCaptureOutline();
            }
        }
        finally
        {
            Handles.zTest = previousDepthTest;
        }
    }
}
