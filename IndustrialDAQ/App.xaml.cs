using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using IndustrialDAQ.Data.Repositories;
using IndustrialDAQ.Services;
using IndustrialDAQ.ViewModels;
using IndustrialDAQ.Views;

namespace IndustrialDAQ;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            // 登录期间先不守"窗口关完就退出"的规矩：
            // 登录窗一关就成了"最后一个窗口"，会误触发程序退出（主窗口来不及接管）
            // 改成"手动退出"模式，等登录成功开了主窗口再恢复规矩
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var services = new ServiceCollection();

            // 数据访问层（仓储单例，首次解析时自动建库建表）
            services.AddSingleton<ITagRecordRepository, TagRecordRepository>();
            services.AddSingleton<IAlarmRepository, AlarmRepository>();
            services.AddSingleton<IDeviceRepository, DeviceRepository>();
            services.AddSingleton<IOperationLogRepository, OperationLogRepository>();
            services.AddSingleton<IUserRepository, UserRepository>();
            services.AddSingleton<IOfflineCacheService, OfflineCacheService>();
            services.AddSingleton<MainViewModel>();
            services.AddTransient<MainWindow>();

            Services = services.BuildServiceProvider();

            // ===== 门禁：先登录，才放行（微概念⑤）=====
            // 登录窗很轻，不走 DI，手动把仓储递进去
            var login = new LoginWindow(Services.GetRequiredService<IUserRepository>());
            if (login.ShowDialog() == true)
            {
                // 验证过了 → CurrentUser 已 Set → 恢复规矩再开主界面（交接完成）
                ShutdownMode = ShutdownMode.OnLastWindowClose;
                var window = Services.GetRequiredService<MainWindow>();
                window.Show();
            }
            else
            {
                // 取消 / 登录失败关窗 → 门都进不去，程序退出
                Shutdown();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"启动失败: {ex.Message}\n\n{ex.InnerException?.Message}",
                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
