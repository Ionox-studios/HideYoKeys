using System;
using System.Collections.Generic;
using UnityEngine;

internal static class SceneScore
{
    public static IReadOnlyList<ItemScore> Items { get; private set; } = Array.Empty<ItemScore>();
    private static Openable[] openables = Array.Empty<Openable>();

    public static void Refresh()
    {
        Items = UnityEngine.Object.FindObjectsByType<ItemScore>(FindObjectsInactive.Include);
        openables = UnityEngine.Object.FindObjectsByType<Openable>(FindObjectsInactive.Include);
    }

    public static void BeginDay()
    {
        Physics.SyncTransforms();
        Refresh();
        HashSet<DragAndDropEvents> storedItems = CollectStoredItems();
        foreach (ItemScore item in Items)
        {
            item.CaptureDayStart(IsStored(item, storedItems));
        }
    }

    internal static HashSet<DragAndDropEvents> CollectStoredItems()
    {
        var items = new HashSet<DragAndDropEvents>();
        foreach (ContainerContents container in UnityEngine.Object.FindObjectsByType<ContainerContents>())
            container.CollectStoredItems(items);
        foreach (DrawerContents drawer in UnityEngine.Object.FindObjectsByType<DrawerContents>())
            drawer.CollectStoredItems(items);
        return items;
    }

    internal static bool IsStored(ItemScore item, HashSet<DragAndDropEvents> storedItems)
    {
        return item.TryGetComponent(out DragAndDropEvents drag) && storedItems.Contains(drag);
    }

    public static int GetTotal()
    {
        int total = GetOpeningScore();
        foreach (ItemScore item in Items)
        {
            if (item != null && item.isActiveAndEnabled)
            {
                total += item.totalScore;
            }
        }

        return total;
    }

    internal static int GetOpeningScore()
    {
        int total = 0;
        foreach (Openable openable in openables)
        {
            if (openable != null)
                total += openable.OpeningScore;
        }

        return total;
    }
}
