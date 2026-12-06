using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using System.Collections.Generic;

namespace ZodiacBuddy;

/// <summary>
///     Utility methods.
/// </summary>
internal static class Util
{

    private static readonly List<(TimeOnly, int, TimeOnly)> BonusLightWindows =
    [
        (new TimeOnly(0, 0), 0, new TimeOnly(2, 0)),
        (new TimeOnly(2, 0), 0, new TimeOnly(4, 0)),
        (new TimeOnly(4, 0), 0, new TimeOnly(6, 0)),
        (new TimeOnly(6, 0), 0, new TimeOnly(8, 0)),
        (new TimeOnly(8, 0), 0, new TimeOnly(10, 0)),
        (new TimeOnly(10, 0), 0, new TimeOnly(12, 0)),
        (new TimeOnly(12, 0), 0, new TimeOnly(14, 0)),
        (new TimeOnly(14, 0), 0, new TimeOnly(16, 0)),
        (new TimeOnly(16, 0), 0, new TimeOnly(18, 0)),
        (new TimeOnly(18, 0), 0, new TimeOnly(20, 0)),
        (new TimeOnly(20, 0), 0, new TimeOnly(22, 0)),
        (new TimeOnly(22, 0), 1, new TimeOnly(0, 0)),
    ];

    /// <summary>
    ///     Read a copy of the item equipped on the slot id. Never throws for an unreadable slot (every-frame path).
    /// </summary>
    /// <param name="index">Slot index of the desired item.</param>
    /// <param name="item">Copy of the equipped item, or default when unreadable.</param>
    /// <returns>False when the inventory, the container or the slot is not available.</returns>
    public static unsafe bool TryGetEquippedItem(int index, out InventoryItem item)
    {
        item = default;

        var im = InventoryManager.Instance();
        if (im == null)
        {
            return false;
        }

        var equipped = im->GetInventoryContainer(InventoryType.EquippedItems);
        if (equipped == null)
        {
            return false;
        }

        var slot = equipped->GetInventorySlot(index);
        if (slot == null)
        {
            return false;
        }

        item = *slot;
        return true;
    }

    /// <summary>
    ///     Return the item equipped on the slot id; an unreadable slot counts as nothing equipped.
    /// </summary>
    /// <param name="index">Slot index of the desired item.</param>
    /// <returns>Equipped item on the slot or the default item 0.</returns>
    public static InventoryItem GetEquippedItem(int index)
    {
        return TryGetEquippedItem(index, out var item) ? item : default;
    }

    public static (DateTime, DateTime)? CurrentBonusLightWindow()
    {
        var now = DateTime.UtcNow;

        foreach (var (start, addDays, end) in BonusLightWindows)
        {
            var startWindow = new DateTime(DateOnly.FromDateTime(now), start, DateTimeKind.Utc);
            var endWindow = new DateTime(DateOnly.FromDateTime(now).AddDays(addDays), end, DateTimeKind.Utc);

            if (now >= startWindow && now < endWindow)
            {
                return (startWindow, endWindow);
            }
        }

        Service.PluginLog.Error($"No bonus light window found for UTC time: {now:O}");
        return null;
    }
}
