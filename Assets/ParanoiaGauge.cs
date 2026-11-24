using System;
using UnityEngine;
using UnityEngine.UI;

public class ParanoiaGauge : MonoBehaviour
{
    [Serializable]
    private class Lamp
    {
        [SerializeField] private Image light;
        [SerializeField] private Image glow;
        [SerializeField] private Sprite dim;
        [SerializeField] private Sprite lit;

        public void SetLit(bool isLit)
        {
            light.sprite = isLit ? lit : dim;
            glow.enabled = isLit;
        }
    }

    [SerializeField] private Lamp[] lamps = Array.Empty<Lamp>();

    private float flickerPhase;
    private int lastFlickeringLamp = -1;

    public void ShowNoise(float noiseFraction, float deltaTime)
    {
        float level = Mathf.Clamp01(noiseFraction) * lamps.Length;
        int solidCount = Mathf.FloorToInt(level);
        float progress = level - solidCount;
        if (solidCount != lastFlickeringLamp || progress == 0f)
        {
            flickerPhase = 0f;
            lastFlickeringLamp = solidCount;
        }

        // Leave longer dark gaps at the start of a stage. Near the next threshold,
        // the lamp is mostly on and only has time for short, quick dips.
        float flickerRate = Mathf.Lerp(2f, 8f, progress);
        float dutyCycle = Mathf.Lerp(0.14f, 0.92f, progress);
        bool flickerOn = progress > 0f && flickerPhase < dutyCycle;
        flickerPhase = Mathf.Repeat(flickerPhase + deltaTime * flickerRate, 1f);

        for (int i = 0; i < lamps.Length; i++)
            lamps[i].SetLit(i < solidCount || (i == solidCount && flickerOn));
    }
}
