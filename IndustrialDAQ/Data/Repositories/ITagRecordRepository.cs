using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Models;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 点位记录仓储接口 —— 数据访问的"能力清单"
/// ViewModel 只依赖接口，不关心背后是 SQL Server 还是别的数据库
/// </summary>
public interface ITagRecordRepository
{
    /// <summary>批量写入（一次入库一批点位）</summary>
    Task InsertBatchAsync(Dictionary<string, double> values);

    /// <summary>按实体自带时间戳批量写入（离线补传用，保留原始采集时间）</summary>
    Task InsertBatchWithTimestampsAsync(List<TagRecord> records);

    /// <summary>历史数据查询（可按点位/时间过滤，按时间升序返回）</summary>
    Task<List<HistoryRecord>> QueryHistoryAsync(string? tagName = null, int limit = 500,
        DateTime? fromTime = null, DateTime? toTime = null);

    /// <summary>总记录数</summary>
    Task<long> GetRecordCountAsync();
}
