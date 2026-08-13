using System;
using System.IO;
using IndustrialDAQ.Models;

namespace IndustrialDAQ.Tests;

public class TagConfigLoaderTests
{
    /// <summary>造一个内容为 content 的临时 JSON 文件,返回路径(用完记得删)</summary>
    private static string 临时Json文件(string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"tagconfigs_test_{Guid.NewGuid():N}.json");
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void 文件不存在_抛出FileNotFoundException()
    {
        // 点位配置和设备的区别:设备允许没有,点位配置缺失是配置错误,必须大声叫出来
        Assert.Throws<FileNotFoundException>(() =>
            TagConfigLoader.Load(Path.Combine(Path.GetTempPath(), "tagconfigs_不存在的文件.json")));
    }

    [Fact]
    public void 正常JSON_解析出点位列表()
    {
        var path = 临时Json文件("""
            { "Tags": [ { "Name": "主电机温度", "HighLimit": 90, "LowLimit": 0 } ] }
            """);
        try
        {
            var result = TagConfigLoader.Load(path);

            Assert.Single(result);
            Assert.Equal("主电机温度", result[0].Name);
            Assert.Equal(90, result[0].HighLimit);
            Assert.Equal(0, result[0].LowLimit);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void JSON是空对象_返回空列表()
    {
        // {} 没有 Tags 字段 → 按没有点位处理,不能崩
        var path = 临时Json文件("{}");
        try
        {
            Assert.Empty(TagConfigLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void JSON内容是null_返回空列表()
    {
        var path = 临时Json文件("null");
        try
        {
            Assert.Empty(TagConfigLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
