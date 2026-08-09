namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 点位记录 —— 对应数据库表 TagRecords
/// 采集到的每个点位数值存一行，带时间戳
/// </summary>
public class TagRecord
{
    /// <summary>自增主键</summary>
    public long Id { get; set; }

    /// <summary>点位名称（如 温度、压力）</summary>
    public string TagName { get; set; } = "";

    /// <summary>数值</summary>
    public double Value { get; set; }

    /// <summary>采集时间（SQL Server 用 datetime2）</summary>
    public DateTime Timestamp { get; set; }
}
