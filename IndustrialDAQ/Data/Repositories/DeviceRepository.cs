using System.Text.Json;
using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Models;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 设备仓储 —— EF Core + SQL Server 实现
/// </summary>
public class DeviceRepository : IDeviceRepository
{
    public DeviceRepository()
    {
        EnsureDatabaseCreated();
    }

    /// <summary>启动时应用迁移：数据库不存在则自动建库建表</summary>
    private void EnsureDatabaseCreated()
    {
        try
        {
            using var db = new AppDbContext();
            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DeviceRepository] 数据库初始化失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 查全部设备（含点位）
    /// Include(d => d.Tags) = 导航属性实战：只查一次数据库，
    /// 把 Devices 和它下面的 Tags 一次性 JOIN 出来，不用手工拼两条查询
    /// </summary>
    public async Task<List<DeviceConfig>> GetConfigsAsync()
    {
        using var db = new AppDbContext();

        var entities = await db.Devices
            .Include(d => d.Tags)              // 导航属性：把每个设备的点位一起查出来
            .AsNoTracking()                    // 只读查询，不跟踪，省内存
            .OrderBy(d => d.Id)
            .ToListAsync();

        // 实体 → 界面配置（数据库样子 → 界面样子）
        return entities.Select(ToConfig).ToList();
    }

    /// <summary>把 devices.json 的设备/点位一次性搬进数据库</summary>
    public async Task ImportFromJsonAsync()
    {
        var configs = DeviceConfigLoader.Load();
        if (configs.Count == 0) return;

        using var db = new AppDbContext();
        foreach (var cfg in configs)
        {
            db.Devices.Add(ToEntity(cfg));
        }
        await db.SaveChangesAsync();
    }

    /// <summary>实体 → DeviceConfig（数据库 → 界面/驱动）</summary>
    private static DeviceConfig ToConfig(Device entity)
    {
        Dictionary<string, object> connParams;
        try
        {
            connParams = JsonSerializer.Deserialize<Dictionary<string, object>>(entity.ConnectionParamsJson) ?? new();
        }
        catch
        {
            connParams = new(); // 解析失败给个空参数，不影响主流程
        }

        return new DeviceConfig
        {
            DbId = entity.Id,
            DeviceId = entity.DeviceId,
            DeviceName = entity.DeviceName,
            Protocol = entity.Protocol,
            ConnectionParams = connParams,
            Tags = entity.Tags.Select(t => new TagConfig
            {
                Name = t.Name,
                Address = t.Address,
                RegisterType = t.RegisterType,
                NodeId = t.NodeId,
                DbNumber = t.DbNumber,
                ByteOffset = t.ByteOffset,
                S7Area = t.S7Area,
                S7DataType = t.S7DataType,
                BitOffset = t.BitOffset,
                Unit = t.Unit,
                HighLimit = t.HighLimit,
                LowLimit = t.LowLimit,
                Scale = t.Scale,
                Offset = t.Offset
            }).ToList()
        };
    }

    /// <summary>DeviceConfig → 实体（devices.json → 数据库）</summary>
    private static Device ToEntity(DeviceConfig cfg)
    {
        return new Device
        {
            DeviceId = cfg.DeviceId,
            DeviceName = cfg.DeviceName,
            Protocol = cfg.Protocol,
            ConnectionParamsJson = JsonSerializer.Serialize(cfg.ConnectionParams),
            Tags = cfg.Tags.Select(t => new Tag
            {
                Name = t.Name,
                Address = t.Address,
                RegisterType = t.RegisterType,
                NodeId = t.NodeId,
                DbNumber = t.DbNumber,
                ByteOffset = t.ByteOffset,
                S7Area = t.S7Area,
                S7DataType = t.S7DataType,
                BitOffset = t.BitOffset,
                Unit = t.Unit,
                HighLimit = t.HighLimit,
                LowLimit = t.LowLimit,
                Scale = t.Scale,
                Offset = t.Offset
            }).ToList()
        };
    }
}
