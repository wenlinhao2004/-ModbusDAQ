using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using IndustrialDAQ.Models;
using IndustrialDAQ.Services;

namespace IndustrialDAQ.ViewModels;

/// <summary>
/// 单设备视图模型 —— 封装一个设备的完整生命周期：驱动 + 管道 + 点位
/// </summary>
public partial class DeviceViewModel : ObservableObject, IDisposable
{
    private IDeviceDriver _driver;
    private readonly DevicePoller _poller = new();

    public long DbId { get; set; }
    public string DeviceId { get; set; }
    public string DeviceName { get; set; } = "";
    public string Protocol { get; set; } = "";

    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private string _statusText = "未连接";
    [ObservableProperty] private string _pipelineStatus = "未启动";

    public int QueueSize => _poller.QueueSize;

    public ObservableCollection<TagViewModel> Tags { get; } = new();
    public List<TagConfig> TagConfigs { get; }

    /// <summary>每次采集完成时触发，主 ViewModel 订阅来统一处理报警和入库</summary>
    public event Action<Dictionary<string, double>>? OnDataReceived;

    /// <summary>管道日志</summary>
    public event Action<string>? OnLog;
    public event Action<Exception>? OnError;

    /// <summary>
    /// 工厂方法 —— 根据协议类型创建驱动
    /// </summary>
    private static IDeviceDriver CreateDriver(string protocol)
    {
        return protocol switch
        {
            "ModbusTCP" or "ModbusRTU" => new ModbusService(),
            "OpcUa" => new OpcUaDriver(),
            "S7" => new S7Driver(),
            _ => throw new ArgumentException($"不支持的协议: {protocol}")
        };
    }

    public DeviceViewModel(DeviceConfig config)
    {
        DbId = config.DbId; // 数据库主键，报警落库时当外键用
        DeviceId = config.DeviceId;
        DeviceName = config.DeviceName;
        Protocol = config.Protocol;

        _driver = CreateDriver(config.Protocol);

        TagConfigs = config.Tags;
        foreach (var tag in TagConfigs)
            Tags.Add(new TagViewModel(tag));

        // 事件监听只挂一次（在"出生"时挂好）
        // 以前挂在 StartPipeline 里：每连接一次多挂一套，断开重连后日志/数据全翻倍
        _poller.OnDataReceived += values => OnDataReceived?.Invoke(values);
        _poller.OnLog += msg => OnLog?.Invoke($"[{DeviceName}] {msg}");
        _poller.OnError += ex => OnError?.Invoke(ex);
    }

    /// <summary>切换协议（重建驱动）</summary>
    public void SwitchProtocol(string newProtocol)
    {
        if (Protocol == newProtocol) return;
        if (IsConnected) return; // 已连接时不允许切换

        _driver.Dispose();
        _driver = CreateDriver(newProtocol);
        Protocol = newProtocol;
    }

    // ==================== 连接 ====================

    public IDeviceDriver? Driver => IsConnected ? _driver : null;

    public async Task<bool> ConnectAsync(Dictionary<string, object> parameters)
    {
        if (IsConnected) await DisconnectAsync();

        try
        {
            bool ok = await _driver.ConnectAsync(parameters);
            if (!ok)
            {
                StatusText = $"[{DeviceName}] 连接失败";
                return false;
            }
        }
        catch (Exception ex)
        {
            StatusText = $"[{DeviceName}] 连接异常: {ex.Message}";
            return false;
        }

        IsConnected = true;
        StatusText = $"[{DeviceName}] 已连接 ({_driver.ConnectionType})";
        StartPipeline();
        return true;
    }

    public async Task DisconnectAsync()
    {
        await _poller.StopAsync();

        _driver.Disconnect();
        IsConnected = false;
        StatusText = $"[{DeviceName}] 未连接";
        PipelineStatus = "未启动";
    }

    // ==================== 管道 ====================

    private void StartPipeline()
    {
        // 启动轮询（事件监听已在构造函数挂好，这里只管启动）
        _poller.Start(_driver, TagConfigs, 1000);

        PipelineStatus = "运行中";

        // UI 刷新循环 —— 消费队列 + 更新状态
        _ = UiRefreshLoop();
    }

    private async Task UiRefreshLoop()
    {
        while (_poller.IsRunning)
        {
            try
            {
                await Task.Delay(200);

                PipelineStatus = $"运行中 | 队列: {_poller.QueueSize}/100";

                while (_poller.TryDequeue(out var values) && values != null)
                {
                    foreach (var tagVm in Tags)
                        if (values.TryGetValue(tagVm.TagName, out var val))
                            tagVm.UpdateValue(val);
                }
            }
            catch (Exception) { break; }
        }
    }

    // ==================== 写入 ====================

    public async Task<bool> WriteTagAsync(TagConfig tag, double value)
    {
        if (!IsConnected)
            throw new InvalidOperationException("设备未连接");

        return await _driver.WriteTagAsync(tag, value);
    }

    public void Dispose() => _driver.Dispose();
}
