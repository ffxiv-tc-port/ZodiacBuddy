using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace ZodiacBuddy.BonusLight;

/// <summary>
///     Configuration class for Nexus relic.
/// </summary>
public class BonusLightConfiguration
{
    private readonly object activeBonusLock = new();
    private volatile uint[] activeBonus = [];

    /// <summary>
    ///     Gets a snapshot of the Territory Id of duty with bonus of light.
    ///     Writers come from the framework thread, a timer thread and the thread pool: the array is never mutated,
    ///     every write swaps the reference, so read it once into a local and enumerate that.
    /// </summary>
    [JsonIgnore] public IReadOnlyList<uint> ActiveBonus => activeBonus;

    /// <summary>
    ///     Check whether a territory is in the active bonus list.
    /// </summary>
    /// <param name="territoryId">Territory ID.</param>
    /// <returns>True if the territory currently has the bonus.</returns>
    public bool HasActiveBonus(uint territoryId)
    {
        return Array.IndexOf(activeBonus, territoryId) >= 0;
    }

    /// <summary>
    ///     Add a territory to the active bonus list.
    /// </summary>
    /// <param name="territoryId">Territory ID.</param>
    /// <returns>False if it was already in the list.</returns>
    public bool TryAddActiveBonus(uint territoryId)
    {
        lock (activeBonusLock)
        {
            var current = activeBonus;
            if (Array.IndexOf(current, territoryId) >= 0)
            {
                return false;
            }

            activeBonus = [.. current, territoryId];
            return true;
        }
    }

    /// <summary>
    ///     Clear the active bonus list.
    /// </summary>
    public void ClearActiveBonus()
    {
        lock (activeBonusLock)
        {
            activeBonus = [];
        }
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the information window lists the duties with bonus light
    ///     detected locally. 只管顯示；存檔鍵名沿用舊版的社群同步開關，舊設定照舊生效。
    /// </summary>
    public bool DisplayBonusDuty { get; set; } = false;

    /// <summary>
    ///     Gets or sets a value indicating whether the one-time chat notice about the removed community sync was shown.
    /// </summary>
    public bool CommunitySyncRemovalNoticeShown { get; set; } = false;

    /// <summary>
    ///     Gets or sets a value indicating whether to notify the user of new duty with bonus light when the relic is not
    ///     equipped.
    /// </summary>
    public bool NotifyLightBonusOnlyWhenEquipped { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether play sound when notifying about the bonus of light.
    /// </summary>
    public bool PlaySoundOnLightBonusNotification { get; set; } = true;

    /// <summary>
    ///     Gets or sets the sound to play when notifying about the bonus of light.
    /// </summary>
    public int LightBonusNotificationSound { get; set; } = 9;
}
