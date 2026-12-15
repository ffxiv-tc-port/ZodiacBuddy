using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Gui.Toast;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using System;
using ZodiacBuddy.BonusLight;

namespace ZodiacBuddy.Stages.Novus;

/// <summary>
///     Your buddy for the Novus stage.
/// </summary>
internal class NovusManager : IDisposable
{
    private static readonly BonusLightLevel[] BonusLightValues =
    {
#pragma warning disable format,SA1008,SA1025
        new(8, 4649), // Feeble
        new(16, 4650), // Gentle
        new(32, 4651), // Bright
        new(48, 4652), // Brilliant
        new(96, 4653), // Blinding
        new(128, 4654), // Newborn Star
#pragma warning restore format,SA1008,SA1025
    };

    private readonly NovusWindow window;

    private DateTime? dutyBeginning;
    private bool onDutyFromBeginning;

    /// <summary>
    ///     Initializes a new instance of the <see cref="NovusManager" /> class.
    /// </summary>
    public NovusManager()
    {
        window = new NovusWindow();

        Service.Framework.Update += OnUpdate;
        Service.Toasts.QuestToast += OnToast;
        Service.Interface.UiBuilder.Draw += window.Draw;
        Service.ClientState.TerritoryChanged += OnTerritoryChange;
        Service.DutyState.DutyStarted += OnDutyStart;

        Service.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, "RelicGlass", AddonRelicGlassOnSetupDetour);
    }

    private static NovusConfiguration Configuration => Service.Configuration.Novus;

    /// <inheritdoc />
    public void Dispose()
    {
        Service.Framework.Update -= OnUpdate;
        Service.Interface.UiBuilder.Draw -= window.Draw;
        Service.Toasts.QuestToast -= OnToast;
        Service.ClientState.TerritoryChanged -= OnTerritoryChange;
        Service.DutyState.DutyStarted -= OnDutyStart;

        Service.AddonLifecycle.UnregisterListener(AddonRelicGlassOnSetupDetour);
    }

    private void AddonRelicGlassOnSetupDetour(AddonEvent type, AddonArgs args)
    {
        UpdateRelicGlassAddon(0, 4u);
        UpdateRelicGlassAddon(1, 5u);
    }

    private unsafe void UpdateRelicGlassAddon(int slot, uint nodeId)
    {
        var item = Util.GetEquippedItem(slot);
        if (!NovusRelic.Items.ContainsKey(item.ItemId))
        {
            return;
        }

        var addon = (AtkUnitBase*)Service.GameGui.GetAddonByName("RelicGlass").Address;
        if (addon == null)
        {
            return;
        }

        var component = Util.AsComponent(addon->UldManager.SearchNodeById(nodeId), $"RelicGlass#{nodeId}");
        if (component == null)
        {
            return;
        }

        var lightText = Util.AsTextNode(component->UldManager.SearchNodeById(8), $"RelicGlass#{nodeId}/8");
        if (lightText == null)
        {
            return;
        }

        if (Configuration.ShowNumbersInRelicGlass)
        {
            var value = item.SpiritbondOrCollectability;
            Util.AppendNodeText(lightText, $" {value}/2000");
        }

        if (!Configuration.DontPlayRelicGlassAnimation)
        {
            return;
        }

        var analyzeText = Util.AsTextNode(component->UldManager.SearchNodeById(7), $"RelicGlass#{nodeId}/7");
        if (analyzeText == null)
        {
            return;
        }

        Util.CopyNodeText(lightText, analyzeText);
    }

    private void OnUpdate(IFramework framework)
    {
        try
        {
            if (!Configuration.DisplayRelicInfo)
            {
                window.ShowWindow = false;
                return;
            }

            if (!Util.TryGetEquippedItem(0, out var mainhand) || !Util.TryGetEquippedItem(1, out var offhand))
            {
                window.ShowWindow = false;
                return;
            }

            var shouldShowWindow =
                NovusRelic.Items.ContainsKey(mainhand.ItemId) ||
                NovusRelic.Items.ContainsKey(offhand.ItemId);

            window.ShowWindow = shouldShowWindow;
            window.MainHandItem = mainhand;
            window.OffhandItem = offhand;
        }
        catch (Exception ex)
        {
            Service.PluginLog.Error(ex, $"Unhandled error during {nameof(NovusManager)}.{nameof(OnUpdate)}");
        }
    }

    private void OnToast(ref SeString message, ref QuestToastOptions options, ref bool isHandled)
    {
        try
        {
            OnToastInner(ref message, ref options, ref isHandled);
        }
        catch (Exception ex)
        {
            Service.PluginLog.Error(ex, $"Unhandled error during {nameof(NovusManager)}.{nameof(OnToast)}");
        }
    }

    private void OnToastInner(ref SeString message, ref QuestToastOptions _, ref bool isHandled)
    {
        if (isHandled)
        {
            return;
        }

        // Avoid double display if mainhand AND offhand is equipped
        if (NovusRelic.Items.ContainsKey(Util.GetEquippedItem(0).ItemId) &&
            NovusRelic.Items.TryGetValue(Util.GetEquippedItem(1).ItemId, out var relicName) &&
            message.ToString().Contains(relicName))
        {
            return;
        }

        foreach (var lightLevel in BonusLightValues)
        {
            if (lightLevel.Message.Length == 0 || !message.ToString().Contains(lightLevel.Message))
            {
                continue;
            }

            Service.Plugin.PrintMessage($"光之強度增加了 {lightLevel.Intensity}。");

            var territoryId = Service.ClientState.TerritoryType;
            if (!BonusLightDuty.TryGetValue(territoryId, out var territoryLight))
            {
                return;
            }

            if (territoryLight == null || lightLevel.Intensity <= territoryLight.DefaultLightIntensity)
            {
                return;
            }

            Service.BonusLightManager.AddLightBonus(territoryId, dutyBeginning, onDutyFromBeginning,
                $"偵測到「{territoryLight.DutyName}」有光之加成");
            return;
        }
    }

    private void OnTerritoryChange(ushort territoryId)
    {
        // Reset territory info
        dutyBeginning = null;
        onDutyFromBeginning = false;

        if (!BonusLightDuty.TryGetValue(territoryId, out _))
        {
            return;
        }

        dutyBeginning = DateTime.UtcNow;
    }

    private void OnDutyStart(object? sender, ushort territoryId)
    {
        // Prevent report from player reconnecting during duty or joining an ongoing duty
        // Can set dutyBeginning due to player in cinematic
        onDutyFromBeginning = true;
    }
}
