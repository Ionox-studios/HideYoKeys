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
}
