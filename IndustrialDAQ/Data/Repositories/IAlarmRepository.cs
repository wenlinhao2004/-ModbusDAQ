using IndustrialDAQ.Data.Entities;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 报警仓储接口 —— 报警记录的数据访问契约
/// </summary>
public interface IAlarmRepository
{
    /// <summary>报警触发：插入一条新报警，返回数据库生成的 Id（用于 UI 回填）</summary>
    Task<long> InsertAlarmAsync(AlarmRecord alarm);

    /// <summary>报警恢复：把指定设备+点位"最近一条未恢复"的报警补上恢复时间</summary>
    Task RecoverAlarmAsync(long deviceId, string tagName, DateTime recoverTime);

    /// <summary>报警确认：把指定记录补上确认时间</summary>
    Task AckAlarmAsync(long id, DateTime ackTime);
}
