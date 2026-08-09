namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 操作日志表 —— 谁在什么时候干了什么（审计留痕）
/// 工控系统讲究"可追溯"：出了事能查到是哪个人操作的
/// </summary>
public class OperationLog
{
    public long Id { get; set; }
    public string Operator { get; set; } = "";   // 谁（登录名）
    public string Action { get; set; } = "";     // 干了什么（登录/写入/确认报警/导出）
    public string Target { get; set; } = "";     // 对哪个对象（设备名 / 点位名）
    public string Detail { get; set; } = "";     // 补充细节（如写入的值）
    public DateTime Timestamp { get; set; } = DateTime.Now; // 操作时间
}
