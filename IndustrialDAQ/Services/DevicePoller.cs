using IndustrialDAQ.Models;

namespace IndustrialDAQ.Services;

/// <summary>
/// 设备轮询调度器 —— 独立调度层，封装 DataPipeline + 重连 + 数据过滤
///
/// 职责:
///   - 定时批量采集（Modbus 仅采集 HR，S7/OPC UA 全量）
///   - 断线自动重连（5次指数退避）
///   - 通过事件向 ViewModel 报告数据/日志/错误
///
/// 与 RS485 DAQ 的 PollingScheduler 保持相同架构：
///   调度器（无 UI 依赖）→ OnDataReceived 事件 → ViewModel 更新 UI
/// </summary>
public class DevicePoller : IDisposable
{
    private DataPipeline<Dictionary<string, double>>? _pipeline;
    private IDeviceDriver? _driver;
    private CancellationTokenSource? _timerCts;

    public bool IsRunning => _pipeline?.IsRunning ?? false;
    public int QueueSize => _pipeline?.QueueCount ?? 0;

    /// <summary>每次采集完成时触发</summary>
    public event Action<Dictionary<string, double>>? OnDataReceived;

    /// <summary>内部日志</summary>
    public event Action<string>? OnLog;

    /// <summary>异常通知</summary>
    public event Action<Exception>? OnError;

    /// <summary>
    /// 启动轮询
    /// </summary>
    /// <param name="driver">设备驱动（已连接）</param>
    /// <param name="tags">所有配置点位</param>
    /// <param name="intervalMs">采集间隔（毫秒）</param>
    public void Start(IDeviceDriver driver, List<TagConfig> tags, int intervalMs = 1000)
    {
        if (IsRunning) return;

        _driver = driver;

        // 批量采集时 Modbus 只采 HR，S7/OPC UA 全量采集
        var pollTags = driver is ModbusService
            ? tags.Where(t => t.RegisterType == "HR").ToList()
            : tags;

        _pipeline = new DataPipeline<Dictionary<string, double>>();
        _pipeline.OnLog += msg => OnLog?.Invoke(msg);
        _pipeline.OnError += ex => OnError?.Invoke(ex);

        var capturedDriver = driver;
        var capturedTags = pollTags;

        _pipeline.Start(
            producerFunc: async (ct) =>
            {
                try
                {
                    return await capturedDriver.ReadAllTagsAsync(capturedTags);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    OnLog?.Invoke($"连接断开: {ex.Message}");

                    for (int attempt = 1; attempt <= 5; attempt++)
                    {
                        if (ct.IsCancellationRequested) break;

                        await Task.Delay(attempt * 2000, ct);
                        bool reconnected = await capturedDriver.ReconnectAsync();
                        if (reconnected)
                        {
                            OnLog?.Invoke($"重连成功 (第 {attempt} 次)");
                            return new Dictionary<string, double>();
                        }
                    }
                    throw;
                }
            },
            consumerAction: (values) =>
            {
                OnDataReceived?.Invoke(values);
            },
            produceIntervalMs: intervalMs,
            boundedCapacity: 100
        );

        // UI 刷新循环
        _timerCts = new CancellationTokenSource();
        _ = UiRefreshLoop(_timerCts.Token);
    }

    /// <summary>停止轮询</summary>
    public async Task StopAsync()
    {
        _timerCts?.Cancel();
        _timerCts?.Dispose();
        _timerCts = null;

        if (_pipeline != null)
        {
            await _pipeline.StopAsync();
            _pipeline.Dispose();
            _pipeline = null;
        }
    }

    /// <summary>
    /// 从管道结果队列消费数据，放到 ResultQueue 里给外部取用
    /// </summary>
    public bool TryDequeue(out Dictionary<string, double>? values)
    {
        values = null;
        return _pipeline?.ResultQueue.TryDequeue(out values) == true;
    }

    /// <summary>UI 刷新定时器（供外部 ViewModel 消费队列数据）</summary>
    private async Task UiRefreshLoop(CancellationToken ct)
    {
        // 这个循环只是心跳，实际数据消费在外部通过 TryDequeue 进行
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(200, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    public void Dispose()
    {
        _timerCts?.Cancel();
        _timerCts?.Dispose();
        _pipeline?.Dispose();
    }
}
