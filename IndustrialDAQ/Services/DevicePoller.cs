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
    public void Start(IDeviceDriver driver, List<TagConfig> tags, int intervalMs = 1000) // 采集间隔默认 1 秒
    {
        if (IsRunning) return;

        _driver = driver;

        // 批量采集时 Modbus 只采 HR，S7/OPC UA 全量采集
        var pollTags = driver is ModbusService
            ? tags.Where(t => t.RegisterType == "HR").ToList()
            : tags;

        _pipeline = new DataPipeline<Dictionary<string, double>>();
        _pipeline.OnLog += msg => OnLog?.Invoke(msg);// 转发日志事件
        _pipeline.OnError += ex => OnError?.Invoke(ex);// 转发异常事件

        var capturedDriver = driver;// 捕获闭包变量，避免 lambda 内部引用外部变量导致的潜在问题
        var capturedTags = pollTags;// 捕获闭包变量，避免 lambda 内部引用外部变量导致的潜在问题

        _pipeline.Start(
            producerFunc: async (ct) =>   // 生产者函数：采集数据
            {
                try
                {
                    return await capturedDriver.ReadAllTagsAsync(capturedTags);// 采集数据
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)// 捕获异常，尝试重连
                {
                    OnLog?.Invoke($"连接断开: {ex.Message}");

                    for (int attempt = 1; attempt <= 5; attempt++)// 最多尝试 5 次重连
                    {
                        if (ct.IsCancellationRequested) break;// 如果取消了，就不再尝试重连

                        await Task.Delay(attempt * 2000, ct);// 指数退避：2s, 4s, 6s, 8s, 10s
                        bool reconnected = await capturedDriver.ReconnectAsync();// 尝试重连
                        if (reconnected)                    // 如果重连成功，返回空数据，避免外部处理异常
                        {
                            OnLog?.Invoke($"重连成功 (第 {attempt} 次)");// 记录日志
                            return new Dictionary<string, double>();// 返回空数据，避免外部处理异常
                        }
                    }
                    throw;
                }
            },
            consumerAction: (values) =>   // 消费者函数：处理采集到的数据
            {
                OnDataReceived?.Invoke(values);// 触发事件，通知外部 ViewModel 更新 UI
            },
            produceIntervalMs: intervalMs,// 采集间隔
            boundedCapacity: 100         // 队列容量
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
