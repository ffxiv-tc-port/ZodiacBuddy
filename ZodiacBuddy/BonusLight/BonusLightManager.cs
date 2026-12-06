using FFXIVClientStructs.FFXIV.Client.UI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Threading;
using ZodiacBuddy.Stages.Brave;
using ZodiacBuddy.Stages.Novus;

namespace ZodiacBuddy.BonusLight;

/// <summary>
///     Manager for tracking bonus light.
///     只用本機偵測：刻意不連任何第三方伺服器（上游的社群同步無法確認適用台服，且回報會送出角色識別碼）。
/// </summary>
public class BonusLightManager : IDisposable
{
    private readonly Timer resetTimer;

    /// <summary>
    ///     Initializes a new instance of the <see cref="BonusLightManager" /> class.
    /// </summary>
    public BonusLightManager()
    {
        var timeOfDay = DateTime.UtcNow.TimeOfDay;
        var nextEvenHour = timeOfDay.Hours % 2 == 0
            ? TimeSpan.FromHours(timeOfDay.Hours + 2)
            : TimeSpan.FromHours(timeOfDay.Hours + 1);
        var delta = nextEvenHour - timeOfDay;

        Service.ClientState.Login += OnLogin;
        Service.ClientState.Logout += OnLogout;

        if (Service.ClientState.IsLoggedIn)
        {
            OnLogin();
        }

        resetTimer = new Timer(_ => ResetBonus(), null, delta, TimeSpan.FromHours(2));
    }

    private static BonusLightConfiguration LightConfiguration
        => Service.Configuration.BonusLight;

    /// <inheritdoc />
    public void Dispose()
    {
        Service.ClientState.Login -= OnLogin;
        Service.ClientState.Logout -= OnLogout;
        resetTimer.Dispose();
    }

    /// <summary>
    ///     Update the bonus light configuration and play any notifications required.
    /// </summary>
    /// <param name="territoryId">Territory ID.</param>
    /// <param name="detectionTime">DateTime of the detection.</param>
    /// <param name="onDutyFromBeginning">Define if the player has join an ongoing duty or has reconnected.</param>
    /// <param name="message">Message to display.</param>
    public void AddLightBonus(uint territoryId, DateTime? detectionTime, bool onDutyFromBeginning, string message)
    {
        if (LightConfiguration.HasActiveBonus(territoryId))
        {
            return;
        }

        NotifyLightBonus([message]);

        // Don't add incomplete duty
        if (!onDutyFromBeginning || detectionTime == null)
        {
            return;
        }

        // Don't add past bonus
        // Remove 5s to ignore the 5 first second of a new window
        // (Reduce false positive due to networking/loading)
        var reportTime = ((DateTime)detectionTime).AddSeconds(-5);
        if (!ReportStillActive(reportTime))
        {
            return;
        }

        LightConfiguration.TryAddActiveBonus(territoryId);
    }

    /// <summary>
    ///     Play any notifications required.
    /// </summary>
    /// <param name="message">Message to display.</param>
    private void NotifyLightBonus(string[] message)
    {
        if (LightConfiguration.NotifyLightBonusOnlyWhenEquipped)
        {
            var mainHand = Util.GetEquippedItem(0);
            var offHand = Util.GetEquippedItem(1);

            if (!NovusRelic.Items.ContainsKey(mainHand.ItemId) &&
                !NovusRelic.Items.ContainsKey(offHand.ItemId) &&
                !BraveRelic.Items.ContainsKey(mainHand.ItemId) &&
                !BraveRelic.Items.ContainsKey(offHand.ItemId))
            {
                return;
            }
        }

        foreach (var s in message)
        {
            Service.Plugin.PrintMessage(s);
        }

        if (LightConfiguration.PlaySoundOnLightBonusNotification)
        {
            var soundId = (uint)LightConfiguration.LightBonusNotificationSound;
            UIGlobals.PlayChatSoundEffect(soundId);
        }
    }

    private void ResetBonus()
    {
        LightConfiguration.ClearActiveBonus();
    }

    // 舊版開過社群同步的使用者：登入後在聊天欄說明一次連線已移除，旗標存檔後不再出現。
    private void OnLogin()
    {
        if (!LightConfiguration.DisplayBonusDuty || LightConfiguration.CommunitySyncRemovalNoticeShown)
        {
            return;
        }

        LightConfiguration.CommunitySyncRemovalNoticeShown = true;
        Service.Configuration.Save();
        Service.Plugin.PrintMessage(
            "光之加成的社群伺服器同步已移除：插件不再向第三方伺服器取得或回報光之加成。" +
            "資訊視窗只會列出你自己在副本中偵測到的加成。" +
            "原因：該伺服器的資料無法確認適用於台服，回報也會送出可辨認角色的識別碼。");
    }

    private void OnLogout(int type, int code)
    {
        ResetBonus();
    }

    private void OnLastReportResponse(string content)
    {
        var reports = JsonConvert.DeserializeObject<List<Report>>(content);
        if (reports == null || reports.Count == 0)
        {
            return;
        }

        var listUpdated = new List<string> {"偵測到新的光之加成"};
        foreach (var report in reports)
        {
            if (ReportStillActive(report.Date) &&
                BonusLightDuty.TryGetValue(report.TerritoryId, out var duty) &&
                LightConfiguration.TryAddActiveBonus(report.TerritoryId))
            {
                listUpdated.Add($" {duty!.DutyName}"); // This '' is an arrow in game
            }
        }

        if (listUpdated.Count > 1)
        {
            NotifyLightBonus(listUpdated.ToArray());
        }
    }

    private bool ReportStillActive(DateTime reportDateTime)
    {
        var timeOfDay = DateTime.UtcNow.TimeOfDay;
        var lastEvenHour = timeOfDay.Hours % 2 == 0
            ? TimeSpan.FromHours(timeOfDay.Hours)
            : TimeSpan.FromHours(timeOfDay.Hours - 1);
        var deltaSinceLastEvenHour = timeOfDay - lastEvenHour;
        return reportDateTime >= DateTime.UtcNow.Subtract(deltaSinceLastEvenHour);
    }
}
