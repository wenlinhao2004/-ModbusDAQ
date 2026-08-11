using IndustrialDAQ.Data.Entities;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 操作日志仓储接口 —— 谁在什么时候干了什么（审计留痕）
/// </summary>
public interface IOperationLogRepository
{
    /// <summary>记一条操作日志（登录/连接/写入/确认报警/导出等）</summary>
    Task AddAsync(string operatorName, string action, string target, string detail);

    /// <summary>查最近 N 条操作日志（新的在前，操作日志页用）</summary>
    Task<List<OperationLog>> GetRecentAsync(int limit);
}
