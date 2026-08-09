namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 报警记录 —— 对应数据库表 AlarmRecords
/// 一条记录 = 一次报警的完整生命周期（发生 → 恢复 → 确认）
/// 带问号的可空时间 = 该阶段还没发生（数据库 NULL）
/// </summary>
public class AlarmRecord
{
    /// <summary>自增主键</summary>
    public long Id { get; set; }

    /// <summary>
    /// 外键 → Device.Id：这条报警属于哪个设备
    /// 可空：老数据（设备档案入库前的报警）没有外键，只有 DeviceName 文本
    /// </summary>
    public long? DeviceId { get; set; }

    /// <summary>设备名（文本冗余，方便直接看；外键才是正式关联）</summary>
    public string DeviceName { get; set; } = "";

    /// <summary>导航属性 —— 回到这条报警所属的设备</summary>
    public Device? Device { get; set; }

    /// <summary>点位名（如 温度）</summary>
    public string TagName { get; set; } = "";

    /// <summary>报警触发时的数值</summary>
    public double Value { get; set; }

    /// <summary>报警限值</summary>
    public double Limit { get; set; }

    /// <summary>报警类型（高报警 / 低报警）</summary>
    public string Type { get; set; } = "";

    /// <summary>发生时间（必填）</summary>
    public DateTime AlarmTime { get; set; }

    /// <summary>恢复时间（可空 = 还没恢复）</summary>
    public DateTime? RecoverTime { get; set; }

    /// <summary>确认时间（可空 = 还没确认）</summary>
    public DateTime? AckTime { get; set; }
}
