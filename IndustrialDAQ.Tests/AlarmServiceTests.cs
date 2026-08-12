using System;
using System.Collections.Generic;
using System.Text;

using IndustrialDAQ.Models;
using IndustrialDAQ.Services;

namespace IndustrialDAQ.Tests;

public class AlarmServiceTests
{
    [Fact]
    public void 温度超过上限_应该产生一条高报警()
    {
        // Arrange:摆道具 —— 造一个"主电机温度"点位,上限90,下限0;当前温度95
        var service = new AlarmService();
        var tags = new List<TagConfig>
          {
              new TagConfig { Name = "主电机温度", HighLimit = 90, LowLimit = 0 }
          };
        var values = new Dictionary<string, double> { ["主电机温度"] = 95 };

        // Act:上场 —— 调用被测方法
        var alarms = service.CheckLimits(1, "1号机", tags, values);

        // Assert:验结果 —— 必须且只能报一条,类型是"高报警"
        Assert.Single(alarms);
        Assert.Equal("高报警", alarms[0].Type);
    }


    [Fact]
    public void 越限_恢复_再越限_完整生命周期_3次报警2次恢复()
    {
        // Arrange:摆道具 + 装一个"偷听器",数恢复事件发生几次
        var service = new AlarmService();
        var tags = new List<TagConfig>
      {
          new TagConfig { Name = "主电机温度", HighLimit = 90, LowLimit = 0 }
      };
        int clearCount = 0;
        service.OnAlarmClear += (deviceId, tagName) => clearCount++;

        // ① 95 → 超限,报第 1 次
        var alarms1 = service.CheckLimits(1, "1号机", tags,
            new Dictionary<string, double> { ["主电机温度"] = 95 });
        Assert.Single(alarms1);

        // ② 85 → 恢复,不报;偷听器数到 1
        var alarms2 = service.CheckLimits(1, "1号机", tags,
            new Dictionary<string, double> { ["主电机温度"] = 85 });
        Assert.Empty(alarms2);

        // ③ 96 → 又超限,报第 2 次(本本刚撕空,新报警!)
        var alarms3 = service.CheckLimits(1, "1号机", tags,
            new Dictionary<string, double> { ["主电机温度"] = 96 });
        Assert.Single(alarms3);

        // ④ 80 → 恢复,不报;偷听器数到 2
        var alarms4 = service.CheckLimits(1, "1号机", tags,
            new Dictionary<string, double> { ["主电机温度"] = 80 });
        Assert.Empty(alarms4);

        // ⑤ 95 → 又超限,报第 3 次(温度回到 95,照样是新报警)
        var alarms5 = service.CheckLimits(1, "1号机", tags,
            new Dictionary<string, double> { ["主电机温度"] = 95 });
        Assert.Single(alarms5);

        // 收尾:整个生命周期,恢复事件必须恰好触发 2 次
        Assert.Equal(2, clearCount);
    }


    [Theory]
    [InlineData(90, 90, 0, null)]      // 第0组:等于上限,不报警
    [InlineData(95, 90, 0, "高报警")]   // 第1组:超上限
    [InlineData(80, 90, 85, "低报警")]  // 第2组:低于下限
    [InlineData(85, 90, 0, null)]       // 第3组:正常,不报警
    public void 越限判断_多组数据(
        double val, double high, double low, string? expectedType)
    {
        // Arrange:用这组数据摆道具
        var service = new AlarmService();
        var tags = new List<TagConfig>
      {
          new TagConfig { Name = "温度", HighLimit = high, LowLimit = low }
      };
        var values = new Dictionary<string, double> { ["温度"] = val };

        // Act
        var alarms = service.CheckLimits(1, "1号机", tags, values);

        // Assert:预期"不报警"就断言空,否则断言报了且类型对
        if (expectedType == null)
            Assert.Empty(alarms);
        else
        {
            Assert.Single(alarms);
            Assert.Equal(expectedType, alarms[0].Type);
        }
    }
}
