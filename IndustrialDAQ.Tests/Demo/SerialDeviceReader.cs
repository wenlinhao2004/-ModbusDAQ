namespace IndustrialDAQ.Tests.Demo;

/// <summary>
/// 真插头:串口住在它家。真实项目里这里会发串口指令、等设备回话、解析数值。
/// 演示用:故意让它炸——证明"没真设备,它就跑不了"。
/// </summary>
public class SerialDeviceReader : IDeviceReader
{
    public double ReadValue(string tagName)
    {
        throw new NotSupportedException("真串口!没插设备跑不了");
    }
}
