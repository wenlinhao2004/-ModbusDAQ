using IndustrialDAQ.Data.Entities;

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
}
