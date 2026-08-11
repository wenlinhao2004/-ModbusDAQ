using IndustrialDAQ.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 操作日志仓储 —— EF Core + SQL Server 实现
/// </summary>
public class OperationLogRepository : IOperationLogRepository
{
    public async Task AddAsync(string operatorName, string action, string target, string detail)
    {
        using var db = new AppDbContext();
        db.OperationLogs.Add(new OperationLog
        {
            Operator = operatorName,
            Action = action,
            Target = target,
            Detail = detail,
            Timestamp = DateTime.Now
        });
        await db.SaveChangesAsync();
    }

    public async Task<List<OperationLog>> GetRecentAsync(int limit)
    {
        using var db = new AppDbContext();
        return await db.OperationLogs
            .AsNoTracking()
            .OrderByDescending(o => o.Id) // 新的在前
            .Take(limit)
            .ToListAsync();
    }
}
