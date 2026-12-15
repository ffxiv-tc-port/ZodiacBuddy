using Lumina.Excel.Sheets;

namespace ZodiacBuddy.BonusLight;

/// <summary>
///     Define the quantity of light gain and it's log message.
/// </summary>
public class BonusLightLevel
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="BonusLightLevel" /> class.
    /// </summary>
    /// <param name="intensity">Light intensity.</param>
    /// <param name="rowId">Log messageID.</param>
    public BonusLightLevel(uint intensity, uint rowId)
    {
        Intensity = intensity;

        // 查不到列＝空字串且不擲（擲了是 NovusManager 靜態初始化失敗＝整個插件載入失敗）；比對端要跳過空字串。
        Message = Service.DataManager.Excel.GetSheet<LogMessage>()
            .GetRowOrDefault(rowId)?
            .Text.ExtractText() ?? string.Empty;
        if (Message.Length == 0)
        {
            Service.PluginLog.Warning($"LogMessage {rowId} 查不到或是空的，光之強度 {intensity} 的提示訊息將無法辨識");
        }
    }

    /// <summary>
    ///     Gets the intensity of light.
    /// </summary>
    public uint Intensity { get; }

    /// <summary>
    ///     Gets the toast message.
    /// </summary>
    public string Message { get; }
}
