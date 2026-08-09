using IndustrialDAQ.Models;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 设备仓储接口 —— 设备档案的数据访问契约
/// </summary>
public interface IDeviceRepository
{
    /// <summary>
    /// 查全部设备（连带点位一起查出来 —— 导航属性 Include）
    /// 返回界面用的 DeviceConfig，方便主流程零改动复用
    /// </summary>
    Task<List<DeviceConfig>> GetConfigsAsync();

    /// <summary>
    /// 首次启动导入：把 devices.json 里的设备/点位搬进数据库
    /// 以后改设备配置改数据库，不再动 JSON 文件
    /// </summary>
    Task ImportFromJsonAsync();
}
