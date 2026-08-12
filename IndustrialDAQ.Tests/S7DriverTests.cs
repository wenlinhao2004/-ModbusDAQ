using IndustrialDAQ.Services;

namespace IndustrialDAQ.Tests;

/// <summary>
/// S7Driver 字节换算的往返测试:
/// 值 → ConvertToBytes(写成 S7 大端字节) → ConvertFromBytes(读回 PC 值)
/// 绕一圈必须回到原点——回不来就是大小端/类型转换的 bug
/// </summary>
public class S7DriverTests
{
    [Theory]
    [InlineData("BYTE", 200.0)]
    [InlineData("INT", -12345.0)]
    [InlineData("DINT", 123456789.0)]
    [InlineData("REAL", 100.5)]
    public void 写进去再读回来_值必须还原(string dataType, double value)
    {
        byte[] bytes = S7Driver.ConvertToBytes(value, dataType, 0);
        double result = S7Driver.ConvertFromBytes(bytes, dataType, 0);

        Assert.Equal(value, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    public void BOOL_写1到任一位_读回必须还是1(int bitOffset)
    {
        byte[] bytes = S7Driver.ConvertToBytes(1.0, "BOOL", bitOffset);
        double result = S7Driver.ConvertFromBytes(bytes, "BOOL", bitOffset);

        Assert.Equal(1.0, result);
    }

    [Fact]
    public void BOOL_写0_读回是0()
    {
        byte[] bytes = S7Driver.ConvertToBytes(0.0, "BOOL", 0);
        double result = S7Driver.ConvertFromBytes(bytes, "BOOL", 0);

        Assert.Equal(0.0, result);
    }
}
