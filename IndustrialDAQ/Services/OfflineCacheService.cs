using IndustrialDAQ.Data;
using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Services;

/// <summary>
/// 离线缓存 + 补传服务
///
/// 职责：
///   - 断库时把采集数据暂存到本机 SQLite（CacheAsync）
///   - 数据库恢复后按原始时间戳补写回 SQL Server（FlushAsync）
///
/// 设计要点：
///   - _hasData 内存标志：正常时 HasPendingData=false，完全不碰 SQLite（零开销）
///   - 补传分批（100条/批），每批写 SQL Server 成功后才删缓存，失败留到下次
///   - 补传保留原始采集时间戳，保证历史数据时序正确
/// </summary>
public class OfflineCacheService : IOfflineCacheService
{
    private readonly ITagRecordRepository _repository;

    /// <summary>缓存/补传日志（UI 面板可见）</summary>
    public event Action<string>? OnLog;

    /// <summary>是否有积压数据（volatile：跨线程可见）</summary>
    private volatile bool _hasData;

    /// <summary>
    /// 补传互斥锁：启动补传(后台任务) 和 采集补传(每轮采集) 可能并发触发，
    /// 不加锁会读到同一批缓存重复补传（产生重复数据）
    /// </summary>
    private readonly SemaphoreSlim _flushLock = new(1, 1);

    /// <summary>补传每批条数 —— 不大不小，1小时积压约36批清空</summary>
    private const int BatchSize = 100;

    public bool HasPendingData => _hasData;

    public OfflineCacheService(ITagRecordRepository repository)
    {
        _repository = repository;

        // 建库建表（缓存表结构固定，无需 Migration，EnsureCreated 即可）
        using var db = new CacheDbContext();
        db.Database.EnsureCreated();
    }

    /// <summary>暂存：写 SQL Server 失败时，把这一轮数据存进 SQLite（保留原始采集时间）</summary>
    public async Task CacheAsync(Dictionary<string, double> values, DateTime timestamp)
    {
        using var db = new CacheDbContext();
        foreach (var kv in values)
        {
            db.CachedRecords.Add(new TagRecord
            {
                TagName = kv.Key,
                Value = kv.Value,
                Timestamp = timestamp
            });
        }
        await db.SaveChangesAsync();

        // 只在"开始缓存"那一刻打一条日志（_hasData 从 false 翻 true），断库期间不刷屏
        if (!_hasData)
            OnLog?.Invoke("开始缓存（数据库不可用，数据转入本地）");
        _hasData = true;
    }

    /// <summary>补传：把积压数据逐批写回 SQL Server，成功一批删一批，全部清空后复位标志</summary>
    public async Task<int> FlushAsync()
    {
        // 加锁：并发补传会读到同一批缓存 → 重复补传 → 重复数据
        await _flushLock.WaitAsync();
        try
        {
            // 等锁时另一个补传可能已清空缓存，进来后重新检查
            if (!_hasData) return 0; // 没有积压，SQLite 碰都不碰

            OnLog?.Invoke("开始补传…");
            int total = 0;
            while (true)
            {
                // ① 取最早一批缓存（按原始采集时间正序，最旧的先补）
                List<TagRecord> batch;
                using (var db = new CacheDbContext())
                {
                    batch = await db.CachedRecords
                        .AsNoTracking()
                        .OrderBy(r => r.Timestamp)
                        .Take(BatchSize)
                        .ToListAsync();
                }
                if (batch.Count == 0) break; // 缓存清空了

                // ② 补写回 SQL Server（实体自带原始时间戳，不走 DateTime.Now）
                try
                {
                    await _repository.InsertBatchWithTimestampsAsync(batch);
                }
                catch (Exception ex)
                {
                    // SQL Server 又断了：已补的保留，剩下的等下次
                    // 外层异常只是壳，内层 SqlException 才是真原因
                    var detail = ex.InnerException?.Message ?? ex.Message;
                    OnLog?.Invoke($"补传中断（已补 {total} 条）: {detail}");
                    return total;
                }

                // ③ 补成功的从缓存删除（本地 SQLite 操作）
                try
                {
                    using var db = new CacheDbContext();
                    db.CachedRecords.RemoveRange(batch);
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    // 删除失败说明缓存还留着，下次会重复补传 —— 记录并继续，不丢数据
                    OnLog?.Invoke($"缓存删除失败（{batch.Count} 条可能重复补传）: {ex.Message}");
                }

                total += batch.Count;
            }

            _hasData = false; // 全部补完，复位标志
            OnLog?.Invoke($"补传完成，共 {total} 条");
            return total;
        }
        finally
        {
            _flushLock.Release();
        }
    }

    /// <summary>积压条数（UI 显示用）</summary>
    public async Task<int> GetCachedCountAsync()
    {
        using var db = new CacheDbContext();
        return await db.CachedRecords.CountAsync();
    }
}
