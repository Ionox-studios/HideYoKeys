using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SoundSpectrum : MaskableGraphic
{
    private const int Columns = 16;
    private const int Rows = 8;
    private const int MaxBursts = 12;

    [SerializeField] private Texture2D litCell;
    [SerializeField, Min(0.1f)] private float burstDuration = 1.6f;

    private readonly List<Burst> bursts = new(MaxBursts);
    private int burstIndex;

    private readonly struct Burst
    {
        public readonly float startTime;
        public readonly float center;
        public readonly float height;
        public readonly float spread;
        public readonly float phase;

        public Burst(float startTime, float strength, float variation)
        {
            this.startTime = startTime;
            center = Mathf.Lerp(4.5f, 10.5f, variation);
            height = Mathf.Lerp(1f, Rows + 0.5f, strength);
            spread = Mathf.Lerp(0.9f, 3.3f, strength);
            phase = variation * Mathf.PI * 2f;
        }
    }

    public override Texture mainTexture => litCell != null ? litCell : base.mainTexture;

    public void PlayBurst(float strength)
    {
        if (bursts.Count == MaxBursts)
            bursts.RemoveAt(0);

        // Vary the peak position between hits without consuming the game's random state.
        float variation = Mathf.Repeat(++burstIndex * 0.618034f, 1f);
        bursts.Add(new Burst(Time.unscaledTime, Mathf.Sqrt(Mathf.Clamp01(strength)), variation));
        SetVerticesDirty();
    }

    public void Clear()
    {
        bursts.Clear();
        SetVerticesDirty();
    }

    private void Update()
    {
        if (bursts.Count == 0)
            return;

        float now = Time.unscaledTime;
        while (bursts.Count > 0 && now - bursts[0].startTime >= burstDuration)
            bursts.RemoveAt(0);

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (litCell == null || bursts.Count == 0)
            return;

        float now = Time.unscaledTime;
        Rect rect = GetPixelAdjustedRect();
        Vector2 pixel = new(rect.width / 390f, rect.height / 153f);
        for (int column = 0; column < Columns; column++)
        {
            float height = 0f;
            foreach (Burst burst in bursts)
            {
                float age = now - burst.startTime;
                float fade = 1f - Mathf.Clamp01(age / burstDuration);
                float distance = (column - burst.center) / burst.spread;
                float gaussian = Mathf.Exp(-0.5f * distance * distance);
                float ripple = 1f + 0.16f * Mathf.Sin(column * 1.8f + age * 15f + burst.phase);
                height = Mathf.Max(height, burst.height * gaussian * ripple * fade);
            }

            for (int row = 0; row < Rows && row < height; row++)
            {
                Color32 tint = color;
                tint.a = (byte)Mathf.RoundToInt(tint.a * Mathf.Clamp01(height - row));
                Vector2 bottomLeft = rect.min + Vector2.Scale(new Vector2(13f + column * 23f, 11f + row * 15f), pixel);
                AddCell(mesh, bottomLeft, Vector2.Scale(new Vector2(20f, 12f), pixel), tint);
            }
        }
    }

    private static void AddCell(VertexHelper mesh, Vector2 origin, Vector2 size, Color32 tint)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(origin, tint, Vector2.zero);
        mesh.AddVert(origin + new Vector2(0f, size.y), tint, Vector2.up);
        mesh.AddVert(origin + size, tint, Vector2.one);
        mesh.AddVert(origin + new Vector2(size.x, 0f), tint, Vector2.right);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index + 2, index + 3, index);
    }
}
