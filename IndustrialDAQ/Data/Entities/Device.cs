namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 设备表 —— 一台采集设备的档案（一台 PLC / 仪表）
/// 一对多关系的"一"端：一个设备挂 N 个点位
/// </summary>
public class Device
{
    public long Id { get; set; }                     // 数据库主键（自增，表内唯一）
    public string DeviceId { get; set; } = "";       // 设备编号（如 dev_a），对外标识
    public string DeviceName { get; set; } = "";     // 设备名称（如 设备 A）
    public string Protocol { get; set; } = "ModbusTCP"; // 通信协议
    public string ConnectionParamsJson { get; set; } = "{}"; // 连接参数：任意键值对，存 JSON 串

    // 导航属性 —— 这个设备下所有点位（"一"端看"多"端）
    public List<Tag> Tags { get; set; } = new();

    // 导航属性 —— 这个设备的历史报警（"一"端再看另一"多"端）
    public List<AlarmRecord> Alarms { get; set; } = new();
}
