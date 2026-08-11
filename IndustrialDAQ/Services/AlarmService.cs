using IndustrialDAQ.Models;

namespace IndustrialDAQ.Services;

/// <summary>
/// 报警服务 —— 检测数值越限并记录报警
/// </summary>
public class AlarmService
{
    private readonly HashSet<string> _activeAlarms = new(); // 防止重复报警

    public event Action<AlarmItem>? OnAlarm;
    public event Action<long, string>? OnAlarmClear; // 带设备Id：同一点位名可能出现在多台设备

    /// <summary>
    /// 断开设备时调用：撕掉这台设备"正在报警"的小纸条
    /// 不撕的话，重连后数值还超限，会被当成"已经在报警"而不再触发（Add 返回 false）
    /// </summary>
    public void ResetDevice(long deviceId)
    {
        _activeAlarms.RemoveWhere(key => key.StartsWith($"{deviceId}:"));
    }

    /// <summary>检查所有点位是否越限</summary>
    public List<AlarmItem> CheckLimits(long deviceId, string deviceName, List<TagConfig> tags, Dictionary<string, double> values)
    {
        var alarms = new List<AlarmItem>();

        foreach (var tag in tags)
        {
            if (!values.TryGetValue(tag.Name, out var val)) continue;

            bool isHigh = val > tag.HighLimit;
            bool isLow = val < tag.LowLimit;

            // 防重复去重键：设备Id + 点位名（两台设备可能有同名点位）
            var key = $"{deviceId}:{tag.Name}";

            if (isHigh || isLow)
            {
                if (_activeAlarms.Add(key)) // 新的报警，防止重复
                {
                    var record = new AlarmItem
                    {
                        DeviceId = deviceId,
                        DeviceName = deviceName,
                        TagName = tag.Name,
                        Value = val,
                        Limit = isHigh ? tag.HighLimit : tag.LowLimit,
                        Type = isHigh ? "高报警" : "低报警",
                        Time = DateTime.Now.ToString("HH:mm:ss")
                    };
                    alarms.Add(record);
                    OnAlarm?.Invoke(record);
                }
            }
            else
            {
                if (_activeAlarms.Remove(key))
                    OnAlarmClear?.Invoke(deviceId, tag.Name);
            }
        }

        return alarms;
    }
}
