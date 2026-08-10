using IndustrialDAQ.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data;

/// <summary>
/// 离线缓存数据库上下文 —— 本机 SQLite，与业务库 SQL Server 完全隔离
/// 断库时暂存采集数据（offline_cache.db），恢复后补传进 SQL Server
/// 复用 TagRecord 实体（字段与 TagRecords 表一致，只是表名不同）
/// </summary>
public class CacheDbContext : DbContext
{
    /// <summary>缓存记录表（结构与 TagRecords 一致）</summary>
    public DbSet<TagRecord> CachedRecords => Set<TagRecord>();

    public CacheDbContext() : base(GetOptions()) { }

    private static DbContextOptions GetOptions()
    {
        var builder = new DbContextOptionsBuilder();
        // 数据库文件放程序运行目录，方便查看排查
        builder.UseSqlite("Data Source=offline_cache.db");
        return builder.Options;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TagRecord>()
            .ToTable("CachedRecords")
            .HasIndex(e => e.Timestamp); // 补传按时间正序取：最旧的先补
    }
}
