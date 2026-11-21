using UnityEngine;

public class ScoreDebugUI : MonoBehaviour
{
    public float panelWidth = 420f;
    public float panelHeight = 500f;

    private ItemScore[] items;
    private Vector2 scrollPosition;

    private void Start()
    {
        RefreshItems();
    }

    private void RefreshItems()
    {
        items = FindObjectsByType<ItemScore>(
            FindObjectsSortMode.None
        );
    }

    private void OnGUI()
    {
        if (items == null)
        {
            return;
        }

        int sceneTotal = 0;

        foreach (ItemScore item in items)
        {
            if (item != null && item.isActiveAndEnabled)
            {
                sceneTotal += item.totalScore;
            }
        }

        GUILayout.BeginArea(
            new Rect(10f, 10f, panelWidth, panelHeight),
            GUI.skin.box
        );

        GUILayout.Label("Scene total: " + sceneTotal);

        if (GUILayout.Button("Refresh item list"))
        {
            RefreshItems();
        }

        GUILayout.Space(10f);

        scrollPosition = GUILayout.BeginScrollView(
            scrollPosition
        );

        foreach (ItemScore item in items)
        {
            if (item == null || !item.isActiveAndEnabled)
            {
                continue;
            }

            GUILayout.BeginVertical(GUI.skin.box);

            GUILayout.Label(
                item.gameObject.name + ": " + item.totalScore
            );

            GUILayout.Label(
                "Distance: " + item.distancePoints
                + "    Drawer: " + item.drawerPoints
            );

            GUILayout.Label(
                "Zone: " + item.zonePoints
                + "    Hidden: " + item.hiddenPoints
            );

            GUILayout.EndVertical();
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}