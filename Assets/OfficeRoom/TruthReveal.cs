using System;
using UnityEngine;

public sealed class TruthReveal : MonoBehaviour
{
    [Serializable]
    private sealed class VariantPair
    {
        public GameObject normal;
        public GameObject bloody;
    }

    [SerializeField] private DayReset dayReset;
    [SerializeField] private VariantPair[] variants;

    private bool revealed;

    public void RevealTruth()
    {
        if (revealed)
            return;

        revealed = true;
        foreach (VariantPair pair in variants)
        {
            if (pair.normal == null || pair.bloody == null)
                continue;

            pair.normal.SetActive(false);
            pair.bloody.SetActive(true);
            dayReset.RegisterReplacement(pair.normal, pair.bloody);
        }

        Physics.SyncTransforms();
        foreach (VariantPair pair in variants)
        {
            if (pair.bloody != null && pair.bloody.activeInHierarchy
                && pair.bloody.TryGetComponent(out ItemScore score))
                score.CaptureDayStart();
        }
    }
}
