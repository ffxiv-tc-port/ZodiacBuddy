using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Lumina.Excel.Sheets;
using System.Collections.Generic;
using System.Linq;
using ZodiacBuddy.BonusLight;
using ZodiacBuddy.Stages.Atma.Data;

namespace ZodiacBuddy;

/// <summary>
///     Static class used to store debug and check functions for dev.
/// </summary>
public static class DebugTools
{
    /// <summary>
    ///     Check that every territory id in the bonus light duty table is the current territory of its duty.
    ///     <p />
    ///     A key passes only if <c>TerritoryType[key].ContentFinderCondition.TerritoryType == key</c>: when a duty moves
    ///     to a new territory the old row keeps its name, so checking the name alone misses it.
    /// </summary>
    public static void CheckBonusLightDutyTerritories()
    {
        var territorySheet = Service.DataManager.GetExcelSheet<TerritoryType>();
        var problems = new List<string>();
        foreach (var (key, duty) in BonusLightDuty.GetDataset())
        {
            var cfc = territorySheet.GetRowOrDefault(key)?.ContentFinderCondition.ValueNullable;
            if (cfc is null || cfc.Value.RowId == 0)
            {
                problems.Add($"{key}（沒有對應的副本）");
            }
            else if (cfc.Value.TerritoryType.RowId != key)
            {
                problems.Add($"{key}（現行是 {cfc.Value.TerritoryType.RowId}）");
            }
            else if (string.IsNullOrWhiteSpace(duty.DutyName))
            {
                problems.Add($"{key}（沒有副本名稱）");
            }
        }

        var sb = new SeStringBuilder()
            .AddUiForeground("[ZodiacBuddy] ", 45);
        if (problems.Count > 0)
        {
            sb.AddText("光之加成副本表有對不上的 territory：")
                .AddText(string.Join("、", problems));
        }
        else
        {
            sb.AddText($"光之加成副本表 {BonusLightDuty.GetDataset().Count} 筆都對得上");
        }

        Service.ChatGui.Print(new XivChatEntry {Type = XivChatType.Echo, Message = sb.BuiltString});
    }

    /// <summary>
    ///     Check that all the territory id in the brave books have a name in Lumina.
    ///     <p />
    ///     If a territory doesn't have a name, it's id have probably changed and will need to be updated in the code.
    /// </summary>
    public static void CheckBraveDutyTerritory()
    {
        var braveTerritories = BraveBook.GetAllValues()
            .SelectMany(it => it.Dungeons.Select(dg => dg.Position))
            .Where(it => string.IsNullOrWhiteSpace(it.PlaceName))
            .ToList();
        var sb = new SeStringBuilder()
            .AddUiForeground("[ZodiacBuddy] ", 45);
        if (braveTerritories.Count != 0)
        {
            sb.AddText("The following territory type id have no name in Lumina: ")
                .AddText(string.Join(", ", braveTerritories.Select(it => it.TerritoryType.RowId)));
        }
        else
        {
            sb.AddText("Nothing to report");
        }

        Service.ChatGui.Print(new XivChatEntry {Type = XivChatType.Echo, Message = sb.BuiltString});
    }
}
