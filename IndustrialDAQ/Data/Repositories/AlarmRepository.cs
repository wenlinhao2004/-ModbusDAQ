using IndustrialDAQ.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 报警仓储 —— EF Core + SQL Server 实现
/// </summary>
public class AlarmRepository : IAlarmRepository
{
    public async Task<long> InsertAlarmAsync(AlarmRecord alarm)
    {
        using var db = new AppDbContext();
        db.AlarmRecords.Add(alarm);
        await db.SaveChangesAsync(); // 保存后 EF 自动把自增 Id 填回 alarm.Id
        return alarm.Id;
    }

    public async Task RecoverAlarmAsync(long deviceId, string tagName, DateTime recoverTime)
    {
        using var db = new AppDbContext();

        // 找到该设备+点位最近一条"还没恢复"的报警（RecoverTime IS NULL → 空值筛选）
        var alarm = await db.AlarmRecords
            .Where(a => a.DeviceId == deviceId && a.TagName == tagName && a.RecoverTime == null)
            .OrderByDescending(a => a.Id)
            .FirstOrDefaultAsync();

        if (alarm != null)
        {
            alarm.RecoverTime = recoverTime; // 补格子，不新建记录
            await db.SaveChangesAsync();
        }
    }

    public async Task AckAlarmAsync(long id, DateTime ackTime)
    {
        using var db = new AppDbContext();
        var alarm = await db.AlarmRecords.FindAsync(id);
        if (alarm != null)
        {
            alarm.AckTime = ackTime;
            await db.SaveChangesAsync();
        }
    }
}
