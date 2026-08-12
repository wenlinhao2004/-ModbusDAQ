namespace IndustrialDAQ.Tests.Demo;

/// <summary>
/// 插座:规定"任何自称 IDeviceReader 的类,必须会 ReadValue"
/// </summary>
public interface IDeviceReader
{
    double ReadValue(string tagName);
}
