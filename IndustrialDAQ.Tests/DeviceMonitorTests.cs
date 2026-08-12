using Moq;
using IndustrialDAQ.Tests.Demo;

namespace IndustrialDAQ.Tests;

public class DeviceMonitorTests
{
    [Fact]
    public void 读到95度_超过上限90_应该报警()
    {
        // 替身工厂造假串口:问"主电机温度"就答 95
        var mock = new Mock<IDeviceReader>();
        mock.Setup(x => x.ReadValue("主电机温度")).Returns(95.0);

        // 被测类插上替身(跟现场插真串口是同一套代码)
        var monitor = new DeviceMonitor(mock.Object);

        // 验证承诺
        Assert.True(monitor.IsOverLimit("主电机温度", 90));
    }

    [Fact]
    public void 插真插头_没设备_应该炸()
    {
        // 对比实验:把替身换成真插头(演示用,它的 ReadValue 故意抛异常)
        var monitor = new DeviceMonitor(new SerialDeviceReader());

        // 真插头一干活就炸,测试断言"它必须炸"——没炸反而算失败
        Assert.Throws<NotSupportedException>(() => monitor.IsOverLimit("主电机温度", 90));
    }
}
