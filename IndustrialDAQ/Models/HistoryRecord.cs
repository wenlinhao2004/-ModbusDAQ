namespace IndustrialDAQ.Models;

/// <summary>
/// 历史数据记录（用于 UI 绑定和 CSV 导出）
/// 与实体 TagRecord 字段一一对应，Timestamp 格式化为字符串方便直接显示
/// </summary>
public class HistoryRecord
{
    public string TagName { get; set; } = "";
    public double Value { get; set; }
    public string Timestamp { get; set; } = "";

    /// <summary>格式化后的显示值</summary>
    public string DisplayValue => $"{Value:F2}";
}
