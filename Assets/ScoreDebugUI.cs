using UnityEngine;

public class ScoreDebugUI : MonoBehaviour
{
    public float panelWidth = 420f;
    public float panelHeight = 500f;

    private Vector2 scrollPosition;

    private void Start()
    {
        SceneScore.RefreshItems();
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(
            new Rect(10f, 10f, panelWidth, panelHeight),
            GUI.skin.box
        );

        GUILayout.Label("Scene total: " + SceneScore.GetTotal());

        if (GUILayout.Button("Refresh item list"))
        {
            SceneScore.RefreshItems();
        }

        GUILayout.Space(10f);

        scrollPosition = GUILayout.BeginScrollView(
            scrollPosition
        );

        foreach (ItemScore item in SceneScore.Items)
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
