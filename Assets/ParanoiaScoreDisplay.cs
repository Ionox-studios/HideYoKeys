using System;
using UnityEngine;
using UnityEngine.UI;

public class ParanoiaScoreDisplay : MaskableGraphic
{
    private const int BarCount = 5;
    private static readonly Color32 PanelColor = new(26, 10, 14, 255);
    private static readonly Color32 Green = new(113, 220, 75, 255);
    private static readonly Color32 Red = new(239, 70, 59, 255);

    private int filledBars;
    private Color32 fillColor;

    internal void ShowScore(long score)
    {
        filledBars = (int)Math.Clamp(score, 0, BarCount);
        fillColor = score is 1 or 4 ? Red : Green;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Vector2 pixel = new(rect.width / 390f, rect.height / 153f);

        // Coordinates are measured from the lower left of the score panel sprite.
        Vector2 coverMin = rect.min + Vector2.Scale(new Vector2(233f, 97f), pixel);
        Vector2 coverMax = rect.min + Vector2.Scale(new Vector2(275f, 148f), pixel);
        mesh.AddVert(coverMin, PanelColor, Vector2.zero);
        mesh.AddVert(new Vector2(coverMin.x, coverMax.y), PanelColor, Vector2.zero);
        mesh.AddVert(coverMax, PanelColor, Vector2.zero);
        mesh.AddVert(new Vector2(coverMax.x, coverMin.y), PanelColor, Vector2.zero);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);

        for (int i = 0; i < filledBars; i++)
        {
            float center = 368.5f - i * 20.75f;
            Vector2 min = rect.min + Vector2.Scale(new Vector2(center - 7f, 100f), pixel);
            Vector2 max = rect.min + Vector2.Scale(new Vector2(center + 7f, 144f), pixel);
            AddBar(mesh, min, max, pixel * 2f);
        }
    }

    private void AddBar(VertexHelper mesh, Vector2 min, Vector2 max, Vector2 corner)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector2(min.x + corner.x, min.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(min.x, min.y + corner.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(min.x, max.y - corner.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(min.x + corner.x, max.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(max.x - corner.x, max.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(max.x, max.y - corner.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(max.x, min.y + corner.y), fillColor, Vector2.zero);
        mesh.AddVert(new Vector2(max.x - corner.x, min.y), fillColor, Vector2.zero);
        for (int i = 1; i < 7; i++)
            mesh.AddTriangle(first, first + i, first + i + 1);
    }
}
