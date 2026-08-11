using IndustrialDAQ.Data.Entities;

namespace IndustrialDAQ.Models;

/// <summary>
/// 操作日志界面模型 —— 操作日志页的一行
/// 数据库实体 OperationLog 不直接绑 UI（拆家规矩：实体管库，模型管界面）
/// </summary>
public class OperationLogItem
{
    public long Id { get; set; }
    public string Operator { get; set; } = "";   // 谁
    public string Action { get; set; } = "";     // 干了什么
    public string Target { get; set; } = "";     // 对哪个对象
    public string Detail { get; set; } = "";     // 补充细节
    public string TimeText { get; set; } = "";   // 时间（显示用，已格式化）

    public static OperationLogItem From(OperationLog log) => new()
    {
        Id = log.Id,
        Operator = log.Operator,
        Action = log.Action,
        Target = log.Target,
        Detail = log.Detail,
        TimeText = log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
    };
}
