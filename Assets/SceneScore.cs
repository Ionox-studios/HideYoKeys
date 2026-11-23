using System;
using System.Collections.Generic;
using UnityEngine;

internal static class SceneScore
{
    public static IReadOnlyList<ItemScore> Items { get; private set; } = Array.Empty<ItemScore>();

    public static void RefreshItems()
    {
        Items = UnityEngine.Object.FindObjectsByType<ItemScore>(FindObjectsInactive.Include);
    }

    public static void BeginDay()
    {
        Physics.SyncTransforms();
        RefreshItems();
        foreach (ItemScore item in Items)
        {
            item.CaptureDayStart();
        }
    }

    public static int GetTotal()
    {
        int total = 0;
        foreach (ItemScore item in Items)
        {
            if (item != null && item.isActiveAndEnabled)
            {
                total += item.totalScore;
            }
        }

        return total;
    }

    public static double ToDisplayScore(int total) => total / 10d;
}
