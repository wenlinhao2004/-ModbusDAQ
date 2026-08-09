namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 点位表 —— 一个数据点位的完整档案（一个传感器 / 寄存器 / OPC 节点）
/// 一对多关系的"多"端：每个点位必须属于某个设备
/// </summary>
public class Tag
{
    public long Id { get; set; }
    public long DeviceId { get; set; }  // 外键 → Device.Id：这是哪个设备的点位

    public string Name { get; set; } = "";           // 点位名称，如 "主电机温度"
    public ushort Address { get; set; }              // Modbus 区内地址
    public string RegisterType { get; set; } = "";   // Modbus 数据区: HR / IR / Coil / DI
    public string NodeId { get; set; } = "";         // OPC UA NodeId
    public int DbNumber { get; set; } = 1;           // S7: DB 块编号
    public int ByteOffset { get; set; } = 0;         // S7: 字节偏移
    public string S7Area { get; set; } = "DB";       // S7: 存储区
    public string S7DataType { get; set; } = "REAL"; // S7: 数据类型
    public int BitOffset { get; set; } = 0;          // S7: BOOL 位偏移
    public string Unit { get; set; } = "";           // 单位，如 "℃"
    public double HighLimit { get; set; }            // 高报警限值
    public double LowLimit { get; set; }             // 低报警限值
    public double Scale { get; set; } = 1.0;         // 缩放系数
    public double Offset { get; set; } = 0.0;        // 偏移量

    // 导航属性 —— 回到它所属的设备（"多"端看"一"端）
    public Device? Device { get; set; }
}
