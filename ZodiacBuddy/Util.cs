using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System;
using System.Collections.Generic;
using System.Text;

namespace ZodiacBuddy;

/// <summary>
///     Utility methods.
/// </summary>
internal static class Util
{
    // 只在框架執行緒（AddonLifecycle 回呼）使用，不加鎖。
    private static readonly HashSet<string> WarnedNodeMismatch = [];

    /// <summary>
    ///     Scale a size written for the default 16 px font to the current font size (already includes GlobalScale).
    ///     Only valid inside an ImGui frame. Not for <c>Window.Size</c>, which the framework multiplies again.
    /// </summary>
    /// <param name="px">Size at the default font size.</param>
    /// <returns>Scaled size.</returns>
    public static float Scale(float px)
    {
        return px * ImGui.GetFontSize() / 16f;
    }

    /// <summary>
    ///     Return the node as a text node, or null when it is missing or not a text node.
    ///     A hard-coded node id that points at another node type after a patch must never reach native SetText.
    /// </summary>
    /// <param name="node">Node found by id.</param>
    /// <param name="where">Addon and node id, for the one-time warning.</param>
    /// <returns>The text node or null.</returns>
    public static unsafe AtkTextNode* AsTextNode(AtkResNode* node, string where)
    {
        if (node == null)
        {
            return null;
        }

        if (node->Type == NodeType.Text)
        {
            return (AtkTextNode*)node;
        }

        WarnNodeMismatchOnce(where, node->Type);
        return null;
    }

    /// <summary>
    ///     Return the component of a component node (type 1000 and above), or null when missing or of another type.
    /// </summary>
    /// <param name="node">Node found by id.</param>
    /// <param name="where">Addon and node id, for the one-time warning.</param>
    /// <returns>The component or null.</returns>
    public static unsafe AtkComponentBase* AsComponent(AtkResNode* node, string where)
    {
        if (node == null)
        {
            return null;
        }

        if ((ushort)node->Type >= 1000 && ((AtkComponentNode*)node)->Component != null)
        {
            return ((AtkComponentNode*)node)->Component;
        }

        WarnNodeMismatchOnce(where, node->Type);
        return null;
    }

    /// <summary>
    ///     Set the node text to its current raw bytes followed by <paramref name="suffix" />.
    ///     Works on raw bytes so that any payload already in the text survives (no UTF-8 round trip).
    /// </summary>
    /// <param name="node">Text node, already type-checked.</param>
    /// <param name="suffix">Plain text to append.</param>
    public static unsafe void AppendNodeText(AtkTextNode* node, string suffix)
    {
        var original = node->NodeText.AsSpan();
        var buffer = new byte[original.Length + Encoding.UTF8.GetByteCount(suffix) + 1];
        original.CopyTo(buffer);
        Encoding.UTF8.GetBytes(suffix, buffer.AsSpan(original.Length));
        node->SetText(buffer);
    }

    /// <summary>
    ///     Copy the raw text bytes of <paramref name="source" /> into <paramref name="target" />.
    /// </summary>
    /// <param name="source">Text node to read.</param>
    /// <param name="target">Text node to write.</param>
    public static unsafe void CopyNodeText(AtkTextNode* source, AtkTextNode* target)
    {
        var original = source->NodeText.AsSpan();
        var buffer = new byte[original.Length + 1];
        original.CopyTo(buffer);
        target->SetText(buffer);
    }

    private static void WarnNodeMismatchOnce(string where, NodeType type)
    {
        if (WarnedNodeMismatch.Add(where))
        {
            Service.PluginLog.Warning($"{where} 的節點型別是 {(ushort)type}，與預期不符（可能是改版換了版面），這次不改動該視窗文字");
        }
    }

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
