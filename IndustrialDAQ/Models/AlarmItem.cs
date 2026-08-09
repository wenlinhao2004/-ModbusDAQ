using CommunityToolkit.Mvvm.ComponentModel;

namespace IndustrialDAQ.Models;

/// <summary>
/// 报警条目 —— 报警面板的界面模型（只负责显示）
/// 与数据库实体 AlarmRecord 分开：界面版时间格式化好直接贴 UI，
/// 数据库版存 DateTime 方便排序筛选
/// </summary>
public partial class AlarmItem : ObservableObject
{
    /// <summary>数据库主键 Id（落库后回填，确认报警时用来精确指认）</summary>
    public long Id { get; set; }

    /// <summary>是否已确认（操作员点过确认按钮）</summary>
    [ObservableProperty] private bool _isAcked;

    /// <summary>是否已恢复（数值回到限值内，报警解除）</summary>
    [ObservableProperty] private bool _isRecovered;

    /// <summary>设备主键（落库时当外键 DeviceId 用）</summary>
    public long DeviceId { get; set; }

    public string DeviceName { get; set; } = string.Empty;
    public string TagName { get; set; } = string.Empty;
    public double Value { get; set; }
    public double Limit { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
}
