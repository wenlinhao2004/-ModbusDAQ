namespace IndustrialDAQ.Tests.Demo;

/// <summary>
/// 被测类:只认插座(IDeviceReader),不认品牌。管插的是真串口还是替身,拿来用就行。
/// </summary>
public class DeviceMonitor
{
    private readonly IDeviceReader _reader;

    public DeviceMonitor(IDeviceReader reader)   // 要插头,不自己造
    {
        _reader = reader;
    }

    public bool IsOverLimit(string tagName, double limit)
    {
        double value = _reader.ReadValue(tagName);   // 管它是真是假,拿来用
        return value > limit;
    }
}
