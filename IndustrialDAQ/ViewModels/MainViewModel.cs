using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Data.Repositories;
using IndustrialDAQ.Models;
using IndustrialDAQ.Services;
using IndustrialDAQ.Views;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace IndustrialDAQ.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AlarmService _alarm = new();
    private readonly SerialPortService _serialPort = new();
    private readonly SettingsService _settings;
    private readonly ITagRecordRepository _repository;
    private readonly IAlarmRepository _alarmRepository;
    private readonly IDeviceRepository _deviceRepository;
    private readonly IOperationLogRepository _opLogRepository;
    private readonly IUserRepository _userRepository;
    private readonly IOfflineCacheService _offlineCache;

    // ==================== 当前登录用户 ====================

    /// <summary>是不是管理员（工具栏"用户管理"按钮可见性 + 命令权限检查）</summary>
    public bool IsAdmin => CurrentUser.IsAdmin;

    /// <summary>工具栏显示当前是谁在操作</summary>
    public string CurrentUserText => $"当前用户：{CurrentUser.DisplayName}（{(CurrentUser.IsAdmin ? "管理员" : "操作员")}）";

    // ==================== 设备管理 ====================

    public ObservableCollection<DeviceViewModel> Devices { get; } = new();

    [ObservableProperty] private DeviceViewModel? _selectedDevice;
    [ObservableProperty] private string _selectedProtocol = "ModbusTCP";

    // ==================== UI 绑定属性 ====================

    [ObservableProperty] private string _ipAddress = "127.0.0.1";
    [ObservableProperty] private string _opcUaEndpointUrl = "opc.tcp://127.0.0.1:4840";
    [ObservableProperty] private string _logIntervalText = "1000";
    [ObservableProperty] private string _logCount = "0";
    [ObservableProperty] private string _alarmCount = "0";
    [ObservableProperty] private int _cachedRecordCount;

    // 串口
    [ObservableProperty] private string _comPort = "COM1";
    [ObservableProperty] private int _baudRate = 9600;
    [ObservableProperty] private string _serialStatus = "串口未打开";

    // 写入
    [ObservableProperty] private TagConfig? _selectedWriteTag;
    [ObservableProperty] private string _writeValueText = "0";
    [ObservableProperty] private string _writeStatus = "";
    public List<TagConfig> WritableTags { get; } = new();

    // 聚合
    public ObservableCollection<TagViewModel> Tags { get; } = new();
    public ObservableCollection<AlarmItem> Alarms { get; } = new();
    public ObservableCollection<string> Logs { get; } = new();
    public ObservableCollection<HistoryRecord> HistoryRecords { get; } = new();
    public ObservableCollection<OperationLogItem> OperationLogItems { get; } = new();
    public List<string> AvailablePorts => SerialPortService.GetAvailablePorts().ToList();

    // 数据库状态
    [ObservableProperty] private string _dbStatus = "数据库未连接";
    [ObservableProperty] private long _dbRecordCount;
    [ObservableProperty] private string _selectedHistoryTag = "全部";
    [ObservableProperty] private int _historyRecordCount;

    // 图表（动态管理）
    public PlotModel PlotModel { get; }
    private readonly Dictionary<string, LineSeries> _seriesMap = new();
    private readonly OxyColor[] _colors = {
        OxyColors.Red, OxyColors.Blue, OxyColors.Green,
        OxyColors.Orange, OxyColors.Purple, OxyColors.Brown,
        OxyColors.Teal, OxyColors.HotPink, OxyColors.Olive, OxyColors.Cyan
    };
    private int _colorIndex;

    public MainViewModel(ITagRecordRepository repository, IAlarmRepository alarmRepository,
        IDeviceRepository deviceRepository, IOperationLogRepository opLogRepository,
        IUserRepository userRepository, IOfflineCacheService offlineCache)
    {
        _repository = repository;
        _alarmRepository = alarmRepository;
        _deviceRepository = deviceRepository;
        _opLogRepository = opLogRepository;
        _userRepository = userRepository;
        _offlineCache = offlineCache;

        // 加载设置
        _settings = SettingsService.Load();
        IpAddress = _settings.IpAddress;
        ComPort = _settings.ComPort;
        BaudRate = _settings.BaudRate;

        // 加载设备配置（从数据库读，首次自动从 JSON 导入）
        _ = LoadDevicesAsync();

        // 操作日志自动搬进来：打开"操作日志"标签就有数据，不用手点刷新
        _ = RefreshOperationLogs();

        // 图表
        PlotModel = new PlotModel { Title = "实时数据趋势" };
        PlotModel.Axes.Add(new DateTimeAxis
        {
            Position = AxisPosition.Bottom, StringFormat = "HH:mm:ss",
            MajorGridlineStyle = LineStyle.Solid, MinorGridlineStyle = LineStyle.Dot
        });
        PlotModel.Axes.Add(new LinearAxis
        {
            Position = AxisPosition.Left,
            MajorGridlineStyle = LineStyle.Solid, MinorGridlineStyle = LineStyle.Dot
        });

        // 报警回调 —— 同一个事件，两个订阅者：报警面板（显示）+ 数据库（落库）
        _alarm.OnAlarm += record => Application.Current.Dispatcher.Invoke(async () =>
        {
            Alarms.Insert(0, record);
            if (Alarms.Count > 200) Alarms.RemoveAt(Alarms.Count - 1);
            AlarmCount = Alarms.Count.ToString();

            try
            {
                // 落库并回填数据库生成的 Id（确认报警时靠它精确指认）
                record.Id = await _alarmRepository.InsertAlarmAsync(new AlarmRecord
                {
                    DeviceId = record.DeviceId,   // 外键：指认这是哪台设备的报警
                    DeviceName = record.DeviceName,
                    TagName = record.TagName,
                    Value = record.Value,
                    Limit = record.Limit,
                    Type = record.Type,
                    AlarmTime = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] 报警写入失败: {ex.Message}");
            }
        });

        // 报警恢复回调 —— 数据库补恢复时间 + 面板标记"已恢复"
        _alarm.OnAlarmClear += (deviceId, tagName) => Application.Current.Dispatcher.Invoke(async () =>
        {
            try
            {
                await _alarmRepository.RecoverAlarmAsync(deviceId, tagName, DateTime.Now);

                // 面板上找到该设备+点位最近一条未恢复的报警，标绿"已恢复"
                var item = Alarms.FirstOrDefault(a => a.DeviceId == deviceId
                    && a.TagName == tagName && !a.IsRecovered);
                if (item != null) item.IsRecovered = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB] 报警恢复更新失败: {ex.Message}");
            }
        });

        _serialPort.OnStatusChanged += msg =>
            Application.Current.Dispatcher.Invoke(() => SerialStatus = msg);

        PropertyChanged += (_, _) => SaveSettings();

        // 缓存/补传日志 → UI 日志面板
        _offlineCache.OnLog += msg => Application.Current.Dispatcher.Invoke(() =>
            Logs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] [离线缓存] {msg}"));

        // 启动补传：上次退出前可能留有积压，开机后等数据库就绪，顺手补上
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(2000); // 等 SQL Server 连接就绪
                if (_offlineCache.HasPendingData)
                {
                    await _offlineCache.FlushAsync();
                    CachedRecordCount = await _offlineCache.GetCachedCountAsync();
                }
            }
            catch (Exception ex)
            {
                // SQL Server 没起来：数据还在 SQLite 里，下次采集成功时会触发补传
                System.Diagnostics.Debug.WriteLine($"[OfflineCache] 启动补传失败: {ex.Message}");
            }
        });
    }

    partial void OnSelectedDeviceChanged(DeviceViewModel? value)
    {
        if (value != null)
        {
            SelectedProtocol = value.Protocol;
            RefreshWritableTags();
        }
    }

    // ==================== 设备加载 ====================

    private async Task LoadDevicesAsync()
    {
        try
        {
            // 先查数据库：Devices 表里有没有设备
            var configs = await _deviceRepository.GetConfigsAsync();

            // 表是空的 = 第一次启动 → 把 devices.json 搬进数据库，再查一次
            if (configs.Count == 0)
            {
                await _deviceRepository.ImportFromJsonAsync();
                configs = await _deviceRepository.GetConfigsAsync();
            }

            foreach (var cfg in configs)
            {
                DeviceViewModel device;
                try
                {
                    device = new DeviceViewModel(cfg);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载设备 '{cfg.DeviceName}' 失败:\n{ex.Message}\n\n" +
                        $"堆栈: {ex.StackTrace}",
                        "设备加载错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    continue;
                }

                // 转发数据事件
                device.OnDataReceived += values =>
                    Application.Current.Dispatcher.Invoke(async () => await OnDeviceData(device, values));

                device.OnLog += msg =>
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        Logs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {msg}");
                        if (Logs.Count > 200) Logs.RemoveAt(Logs.Count - 1);
                    });

                device.OnError += ex =>
                    Application.Current.Dispatcher.Invoke(() =>
                        Logs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] 错误: {ex.Message}"));

                // 加入下拉框列表（这行是设备显示的入口，别漏）
                Devices.Add(device);
            }
            SelectedDevice = Devices.FirstOrDefault();
        }
        catch (Exception ex)
        {
            // 数据库读配置失败：弹窗告知，程序还能开（只是没设备可连）
            MessageBox.Show($"从数据库加载设备失败: {ex.Message}", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task OnDeviceData(DeviceViewModel device, Dictionary<string, double> values)
    {
        var now = DateTime.Now;

        // 报警 + 入库（带设备Id：报警落库时挂外键）
        _alarm.CheckLimits(device.DbId, device.DeviceName, device.TagConfigs, values);// 报警
        try
        {
            await _repository.InsertBatchAsync(values); // 先写刚采集的新数据

            // 有积压才补传（正常时 _hasData=false，这一行直接跳过，零开销）
            if (_offlineCache.HasPendingData)
            {
                await _offlineCache.FlushAsync(); // 再补之前断库期间的旧数据
                CachedRecordCount = await _offlineCache.GetCachedCountAsync();
            }
        }
        catch (Exception ex)
        {
            // 数据库异常不影响采集显示：本轮数据暂存 SQLite，恢复后自动补传
            System.Diagnostics.Debug.WriteLine($"[DB] 写入失败，已缓存到本地: {ex.Message}");
            await _offlineCache.CacheAsync(values, DateTime.Now);
            CachedRecordCount += values.Count;
        }

        // 更新 UI
        foreach (var tagVm in Tags)
            if (values.TryGetValue(tagVm.TagName, out var val))
                tagVm.UpdateValue(val);

        // 更新图表
        foreach (var kv in values)
        {
            var seriesKey = $"[{device.DeviceName}]{kv.Key}";
            if (!_seriesMap.TryGetValue(seriesKey, out var series))
            {
                series = new LineSeries
                {
                    Title = seriesKey,
                    Color = _colors[_colorIndex++ % _colors.Length],
                    StrokeThickness = 1.5,
                    MarkerType = MarkerType.None
                };
                _seriesMap[seriesKey] = series;
                PlotModel.Series.Add(series);
            }
            series.Points.Add(new DataPoint(DateTimeAxis.ToDouble(now), kv.Value));
            if (series.Points.Count > 300) series.Points.RemoveAt(0);
        }
        PlotModel.InvalidatePlot(true);

        LogCount = (int.TryParse(LogCount, out var c) ? c : 0) + 1 + "";
        await RefreshDbStatusAsync();
    }

    private void RefreshWritableTags()
    {
        WritableTags.Clear();
        if (SelectedDevice != null)
            foreach (var tag in SelectedDevice.TagConfigs)
                if (tag.Name is "电机转速" or "阀门开度")
                    WritableTags.Add(tag);
        SelectedWriteTag = WritableTags.FirstOrDefault();
    }

    // ==================== 操作日志 ====================

    /// <summary>
    /// 记一条操作日志（审计留痕）。统一收口：数据库出问题只 Debug 输出，不影响用户操作
    /// 操作人 = 当前登录用户（微概念①：台账记真实操作人，不再是写死的 "admin"）
    /// </summary>
    private async Task LogAsync(string action, string target, string detail = "")
    {
        try
        {
            await _opLogRepository.AddAsync(CurrentUser.Username, action, target, detail);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DB] 操作日志写入失败: {ex.Message}");
        }
    }

    // ==================== 配置持久化 ====================

    private void SaveSettings()
    {
        _settings.IpAddress = IpAddress;
        _settings.ComPort = ComPort;
        _settings.BaudRate = BaudRate;
        _settings.Save();
    }

    // ==================== 命令 ====================

    [RelayCommand]
    private async Task Connect()
    {
        if (SelectedDevice == null) return;

        if (SelectedDevice.IsConnected)
        {
            await SelectedDevice.DisconnectAsync();
            _alarm.ResetDevice(SelectedDevice.DbId); // 撕掉报警小纸条：重连后超限会重新报警
            RemoveDeviceTags(SelectedDevice);
            await LogAsync("断开设备", SelectedDevice.DeviceName, SelectedProtocol);
            return;
        }

        // 同步协议：UI 选的协议可能与设备配置的默认协议不同
        SelectedDevice.SwitchProtocol(SelectedProtocol);

        var parameters = SelectedProtocol switch
        {
            "ModbusTCP" => new Dictionary<string, object>
            {
                { "Mode", "TCP" }, { "IpAddress", IpAddress }
            },
            "ModbusRTU" => new Dictionary<string, object>
            {
                { "Mode", "RTU" }, { "ComPort", ComPort }, { "BaudRate", BaudRate },
                { "Parity", Parity.None }, { "DataBits", 8 }, { "StopBits", StopBits.One }
            },
            "OpcUa" => new Dictionary<string, object>
            {
                { "EndpointUrl", OpcUaEndpointUrl },
                { "Username", _settings.OpcUaUsername },
                { "Password", _settings.OpcUaPassword }
            },
            "S7" => new Dictionary<string, object>
            {
                { "IpAddress", IpAddress }, { "Rack", 0 }, { "Slot", 0 }
            },
            _ => new Dictionary<string, object>()
        };

        bool ok;
        try
        {
            ok = await SelectedDevice.ConnectAsync(parameters);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"连接异常: {ex.Message}", "连接失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (!ok)
        {
            MessageBox.Show("无法连接设备，请检查连接参数后重试。", "连接失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        AddDeviceTags(SelectedDevice);
        await LogAsync("连接设备", SelectedDevice.DeviceName, SelectedProtocol);
        await RefreshDbStatusAsync();
    }

    private void AddDeviceTags(DeviceViewModel device)
    {
        foreach (var tagVm in device.Tags)
        {
            tagVm.DisplayName = $"[{device.DeviceName}] {tagVm.TagName}";
            Tags.Add(tagVm);
        }
    }

    private void RemoveDeviceTags(DeviceViewModel device)
    {
        var toRemove = Tags.Where(t => t.DisplayName.StartsWith($"[{device.DeviceName}]")).ToList();
        foreach (var t in toRemove) Tags.Remove(t);
    }

    [RelayCommand]
    private async Task ClearAlarms()
    {
        // 清除规矩（皇上钦定）：只清"已确认"的报警；没确认的留在面板
        // 有已确认的直接静默清掉（确认一个清一个）；一条都没确认时才弹提示
        var unacked = Alarms.Where(a => !a.IsAcked).ToList();
        var toClear = Alarms.Where(a => a.IsAcked).ToList();

        if (toClear.Count == 0)
        {
            if (unacked.Count > 0)
                MessageBox.Show($"有 {unacked.Count} 条报警未确认，请先确认再清除。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return; // 没有已确认的：一条都不清（或面板本来就空）
        }

        foreach (var a in toClear) Alarms.Remove(a);
        AlarmCount = Alarms.Count.ToString();
        await LogAsync("清除报警面板", "", $"{toClear.Count} 条");
    }

    [RelayCommand]
    private async Task AckAlarm(AlarmItem item)
    {
        if (item == null || item.IsAcked) return;

        try
        {
            // 按 Id 精确指认那条记录，补上确认时间（AckTime 那个格子）
            await _alarmRepository.AckAlarmAsync(item.Id, DateTime.Now);
            item.IsAcked = true; // 面板上标记"已确认"
            await LogAsync("确认报警", item.TagName, $"类型 {item.Type}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DB] 报警确认失败: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task WriteTag()
    {
        // 权限检查（微概念⑦）：写设备是敏感操作，只放管理员过——按钮能藏，命令必须自己把关
        if (!CurrentUser.IsAdmin)
        {
            WriteStatus = "无权限：只有管理员能写入点位";
            return;
        }
        if (SelectedWriteTag == null) { WriteStatus = "请选择要写入的点位"; return; }
        if (!double.TryParse(WriteValueText, out var value)) { WriteStatus = "请输入有效的数值"; return; }
        if (SelectedDevice == null || !SelectedDevice.IsConnected) { WriteStatus = "设备未连接"; return; }

        bool ok = await SelectedDevice.WriteTagAsync(SelectedWriteTag, value);
        WriteStatus = ok
            ? $"✓ 已写入 {SelectedWriteTag.Name} = {value} {SelectedWriteTag.Unit}"
            : "✗ 写入失败";
        if (ok)
            await LogAsync("写入点位", $"{SelectedDevice.DeviceName}.{SelectedWriteTag.Name}",
                $"值 {value} {SelectedWriteTag.Unit}");
    }

    [RelayCommand]
    private async Task QueryHistory()
    {
        var tag = SelectedHistoryTag == "全部" ? null : SelectedHistoryTag;
        var records = await _repository.QueryHistoryAsync(tag, limit: 500);
        HistoryRecords.Clear();
        foreach (var r in records) HistoryRecords.Add(r);
        HistoryRecordCount = HistoryRecords.Count;
        await RefreshDbStatusAsync();
    }

    [RelayCommand]
    private async Task RefreshOperationLogs()
    {
        // 操作日志页：翻台账本，查最近 200 条（谁在什么时候干了什么）
        var logs = await _opLogRepository.GetRecentAsync(200);
        OperationLogItems.Clear();
        foreach (var l in logs) OperationLogItems.Add(OperationLogItem.From(l));
    }

    [RelayCommand]
    private async Task ExportCsv()
    {
        // 权限检查（微概念⑦）：导出带走数据，只放管理员
        if (!CurrentUser.IsAdmin)
        {
            MessageBox.Show("无权限：只有管理员能导出历史数据。", "无权限",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (HistoryRecords.Count == 0)
        {
            MessageBox.Show("请先查询历史数据再导出。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        DataExporter.ExportToCsv(HistoryRecords.ToList());
        await LogAsync("导出历史数据", "", $"{HistoryRecords.Count} 条");
    }

    private async Task RefreshDbStatusAsync()
    {
        DbRecordCount = await _repository.GetRecordCountAsync();
        DbStatus = $"SQL Server | {DbRecordCount:N0} 条";
    }

    [RelayCommand] private void RefreshPorts()
        => OnPropertyChanged(nameof(AvailablePorts));

    [RelayCommand]
    private void OpenUserManagement()
    {
        // 只有管理员能进"人事档案室"（按钮本身就只对管理员可见，命令再兜一层）
        if (!CurrentUser.IsAdmin) return;

        var window = new UserManagementWindow(_userRepository);
        window.Owner = Application.Current.MainWindow;
        window.ShowDialog();
    }

    [RelayCommand]
    private void OpenSerial()
    {
        if (_serialPort.IsOpen) { _serialPort.Close(); return; }
        _serialPort.Open(ComPort, BaudRate);
    }

    [RelayCommand]
    private void SendSerial()
        => _serialPort.SendString($"TEST:{DateTime.Now:HH:mm:ss}");

    // ==================== 生命周期 ====================

    public async Task ShutdownAsync()
    {
        foreach (var dev in Devices)
            await dev.DisconnectAsync();
        _serialPort.Dispose();
        foreach (var dev in Devices)
            dev.Dispose();
    }
}
