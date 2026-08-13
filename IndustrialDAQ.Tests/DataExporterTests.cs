using System.Collections.Generic;
using IndustrialDAQ.Models;
using IndustrialDAQ.Services;

namespace IndustrialDAQ.Tests;

public class DataExporterTests
{
    [Fact]
    public void 空记录_只有标题行()
    {
        var content = DataExporter.BuildCsvContent(new List<HistoryRecord>());
        Assert.Equal("序号,点位名称,数值,时间\r\n", content);
    }

    [Fact]
    public void 一条记录_数值保留两位小数()
    {
        var records = new List<HistoryRecord>
        {
            new HistoryRecord { TagName = "主电机温度", Value = 95.666, Timestamp = "2026-08-13 10:00:00" }
        };

        var content = DataExporter.BuildCsvContent(records);

        var lines = content.TrimEnd().Split("\r\n");
        Assert.Equal("序号,点位名称,数值,时间", lines[0]);
        Assert.Equal("1,主电机温度,95.67,2026-08-13 10:00:00", lines[1]);
    }

    [Fact]
    public void 多条记录_序号递增()
    {
        var records = new List<HistoryRecord>
        {
            new HistoryRecord { TagName = "温度", Value = 1.0, Timestamp = "10:00:00" },
            new HistoryRecord { TagName = "压力", Value = 2.0, Timestamp = "10:00:01" },
            new HistoryRecord { TagName = "流量", Value = 3.0, Timestamp = "10:00:02" },
        };

        var content = DataExporter.BuildCsvContent(records);

        var lines = content.TrimEnd().Split("\r\n");
        Assert.Equal("1,温度,1.00,10:00:00", lines[1]);
        Assert.Equal("2,压力,2.00,10:00:01", lines[2]);
        Assert.Equal("3,流量,3.00,10:00:02", lines[3]);
    }

    [Fact]
    public void 中文点位名_原样保留()
    {
        // 中文是导出到 Excel 的核心场景,点位名必须原样出现在 CSV 里
        var records = new List<HistoryRecord>
        {
            new HistoryRecord { TagName = "主电机温度", Value = 88.5, Timestamp = "10:00:00" }
        };

        var content = DataExporter.BuildCsvContent(records);
        Assert.Contains("主电机温度", content);
    }
}
