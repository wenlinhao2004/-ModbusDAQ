namespace IndustrialDAQ.Services;

/// <summary>
/// 离线缓存 + 补传 —— 写 SQL Server 失败时数据不丢
/// </summary>
public interface IOfflineCacheService
{
    /// <summary>缓存/补传日志（转发到 UI 日志面板）</summary>
    event Action<string>? OnLog;

    /// <summary>是否有积压数据（内存标志，正常时读它代替查 SQLite，零开销）</summary>
    bool HasPendingData { get; }

    /// <summary>暂存：写 SQL Server 失败时调用，这一轮数据存进本机 SQLite</summary>
    Task CacheAsync(Dictionary<string, double> values, DateTime timestamp);

    /// <summary>补传：把积压数据写回 SQL Server，返回补传条数（成功一批删一批）</summary>
    Task<int> FlushAsync();

    /// <summary>当前积压条数（UI 显示用）</summary>
    Task<int> GetCachedCountAsync();
}
