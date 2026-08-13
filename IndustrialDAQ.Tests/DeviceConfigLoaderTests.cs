using System;
using System.IO;
using IndustrialDAQ.Models;

namespace IndustrialDAQ.Tests;

public class DeviceConfigLoaderTests
{
    /// <summary>造一个内容为 content 的临时 JSON 文件,返回路径(用完记得删)</summary>
    private static string 临时Json文件(string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"devices_test_{Guid.NewGuid():N}.json");
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void 文件不存在_返回空列表()
    {
        // 生产环境最常见的场景:第一次运行还没有 devices.json,不能崩
        var path = Path.Combine(Path.GetTempPath(), "devices_不存在的文件.json");
        var result = DeviceConfigLoader.Load(path);
        Assert.Empty(result);
    }

    [Fact]
    public void 正常JSON_反序列化出设备列表()
    {
        var path = 临时Json文件("""
            [
              { "DeviceId": "dev1", "DeviceName": "1号机", "Protocol": "ModbusTCP",
                "Tags": [ { "Name": "温度", "HighLimit": 90, "LowLimit": 0 } ] }
            ]
            """);
        try
        {
            var result = DeviceConfigLoader.Load(path);

            Assert.Single(result);
            Assert.Equal("dev1", result[0].DeviceId);
            Assert.Equal("1号机", result[0].DeviceName);
            Assert.Single(result[0].Tags);
            Assert.Equal("温度", result[0].Tags[0].Name);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void JSON内容是null_返回空列表()
    {
        // 有人手滑把文件写成 "null",不能崩,按没设备处理
        var path = 临时Json文件("null");
        try
        {
            Assert.Empty(DeviceConfigLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void JSON缺少字段_使用默认值()
    {
        // 老配置文件没有新字段:默认协议是 ModbusTCP,不能反序列化成 null 或空引用
        var path = 临时Json文件("""[ { "DeviceId": "dev1" } ]""");
        try
        {
            var result = DeviceConfigLoader.Load(path);

            Assert.Single(result);
            Assert.Equal("ModbusTCP", result[0].Protocol);
            Assert.Empty(result[0].Tags);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
