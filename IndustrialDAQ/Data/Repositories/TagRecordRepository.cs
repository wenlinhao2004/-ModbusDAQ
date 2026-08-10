using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Models;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 点位记录仓储 —— 基于 EF Core + SQL Server 的实现
/// 每次操作创建短生命周期 DbContext（用完即释放，避免长上下文带来的并发/内存问题）
/// </summary>
public class TagRecordRepository : ITagRecordRepository
{
    public TagRecordRepository()
    {
        EnsureDatabaseCreated();
    }

    /// <summary>
    /// 启动时应用迁移：数据库不存在则自动建库建表（Migration 保证只执行一次）
    /// </summary>
    private void EnsureDatabaseCreated()
    {
        try
        {
            using var db = new AppDbContext();
            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TagRecordRepository] 数据库初始化失败: {ex.Message}");
        }
    }

    public async Task InsertBatchAsync(Dictionary<string, double> values) // 一次入库一批点位
    {
        using var db = new AppDbContext();
        var now = DateTime.Now; // 同一批次共用一个时间戳
        foreach (var kv in values)
        {
            db.TagRecords.Add(new TagRecord
            {
                TagName = kv.Key,
                Value = kv.Value,
                Timestamp = now
            });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>按实体自带时间戳批量写入（离线补传用，保留原始采集时间，时序不乱）</summary>
    public async Task InsertBatchWithTimestampsAsync(List<TagRecord> records)
    {
        using var db = new AppDbContext();
        foreach (var record in records)
        {
            // 必须重建新实体：缓存实体带非 0 的 Id，直接 Add 会让 EF 显式插入自增列
            // （SQL Server 会报 IDENTITY_INSERT 错误）。新实体 Id=0，数据库自行分配。
            db.TagRecords.Add(new TagRecord
            {
                TagName = record.TagName,
                Value = record.Value,
                Timestamp = record.Timestamp
            });
        }
        await db.SaveChangesAsync();
    }

    public async Task<List<HistoryRecord>> QueryHistoryAsync(string? tagName = null, int limit = 500,
        DateTime? fromTime = null, DateTime? toTime = null)
    {
        using var db = new AppDbContext();
        var query = db.TagRecords.AsQueryable();

        if (!string.IsNullOrEmpty(tagName))
            query = query.Where(r => r.TagName == tagName);
        if (fromTime.HasValue)
            query = query.Where(r => r.Timestamp >= fromTime.Value);
        if (toTime.HasValue)
            query = query.Where(r => r.Timestamp <= toTime.Value);

        var records = await query
            .OrderByDescending(r => r.Id)
            .Take(limit)
            .Select(r => new HistoryRecord
            {
                TagName = r.TagName,
                Value = r.Value,
                Timestamp = r.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
            })
            .ToListAsync();

        records.Reverse(); // 与旧行为一致：按时间升序返回
        return records;
    }

    public async Task<long> GetRecordCountAsync()
    {
        using var db = new AppDbContext();
        return await db.TagRecords.LongCountAsync();
    }
}
