using System.IO;
using System.Text.Json;
using IndustrialDAQ.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data;

/// <summary>
/// 数据库上下文 —— EF Core 的入口
/// 每个 DbContext 实例代表一次"数据库会话"：
///   跟踪实体变化 → SaveChanges 统一提交
/// 桌面应用最佳实践：每次业务操作创建短生命周期实例，用完即释放
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>点位记录表</summary>
    public DbSet<TagRecord> TagRecords => Set<TagRecord>();

    /// <summary>报警记录表</summary>
    public DbSet<AlarmRecord> AlarmRecords => Set<AlarmRecord>();

    /// <summary>设备表</summary>
    public DbSet<Device> Devices => Set<Device>();

    /// <summary>点位表</summary>
    public DbSet<Tag> Tags => Set<Tag>();

    /// <summary>用户表</summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>操作日志表</summary>
    public DbSet<OperationLog> OperationLogs => Set<OperationLog>();

    public AppDbContext() : base(GetOptions()) { }

    public AppDbContext(DbContextOptions options) : base(options) { }

    /// <summary>
    /// 连接字符串配置（独立文件 datasource.json）
    /// 不放 appsettings.json —— 该文件会被 SettingsService 整体覆盖写
    /// </summary>
    public static string LoadConnectionString()
    {
        const string configFile = "datasource.json";
        try
        {
            if (File.Exists(configFile))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(configFile));
                if (doc.RootElement.TryGetProperty("ConnectionString", out var value))
                    return value.GetString() ?? "";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AppDbContext] 读取连接字符串失败: {ex.Message}");
        }
        return "Server=localhost;Database=IndustrialDAQ;Trusted_Connection=True;TrustServerCertificate=True";
    }

    private static DbContextOptions GetOptions()
    {
        var builder = new DbContextOptionsBuilder();
        builder.UseSqlServer(LoadConnectionString());
        return builder.Options;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TagRecord>();
        entity.ToTable("TagRecords");
        entity.HasIndex(e => e.Timestamp);   // 按时间查历史
        entity.HasIndex(e => e.TagName);     // 按点位查历史
        // Value 不设 precision —— double 默认映射为 float(53)，8 字节双精度，避免精度丢失

        // ===== 设备 ↔ 点位：一对多关系 =====
        // 一个 Device 挂多个 Tag；Tag 用 DeviceId 外键指认它的设备
        modelBuilder.Entity<Device>()
            .ToTable("Devices")
            .HasMany(d => d.Tags)            // "一"端：设备
            .WithOne(t => t.Device)          // "多"端：点位
            .HasForeignKey(t => t.DeviceId); // 外键列：Tag.DeviceId

        modelBuilder.Entity<Tag>()
            .ToTable("Tags")
            .HasIndex(t => new { t.DeviceId, t.Name }); // 按设备查点位

        // ===== 设备 ↔ 报警：第二个一对多 =====
        // 一个 Device 挂多条报警；AlarmRecord.DeviceId 外键指认设备
        // SetNull：设备档案被删时，报警记录保留（历史不能丢），外键置空
        modelBuilder.Entity<AlarmRecord>()
            .ToTable("AlarmRecords")
            .HasOne(a => a.Device)              // 每条报警
            .WithMany(d => d.Alarms)            // 属于一个设备
            .HasForeignKey(a => a.DeviceId)     // 外键列：DeviceId
            .OnDelete(DeleteBehavior.SetNull);

        // ===== 用户表 =====
        modelBuilder.Entity<User>()
            .ToTable("Users")
            .HasIndex(u => u.Username).IsUnique(); // 登录名唯一

        // 种子数据：初始管理员账号（建表时自动插一行）
        // 密码存的是 SHA256("admin") 的哈希，不是明文
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            Username = "admin",
            Password = "8c6976e5b5410415bde908bd4dee15dfb167a9c873fc4bb8a81f6f2ab448a918",
            DisplayName = "管理员",
            Role = "Admin",
            IsActive = true,
            CreatedAt = new DateTime(2026, 8, 9)
        });

        // ===== 操作日志表 =====
        modelBuilder.Entity<OperationLog>()
            .ToTable("OperationLogs")
            .HasIndex(o => o.Timestamp); // 按时间查日志
    }
}
