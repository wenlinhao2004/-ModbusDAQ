using System.Windows;
using System.Windows.Input;
using IndustrialDAQ.Data.Repositories;
using IndustrialDAQ.ViewModels;

namespace IndustrialDAQ.Views;

/// <summary>
/// 登录窗口 code-behind —— 只干两件小事：
/// 1. 组装 ViewModel（登录窗很轻，不走 DI，直接 new）
/// 2. PasswordBox 不能绑定（安全原因），用事件把密码同步给 ViewModel
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(IUserRepository userRepository)
    {
        InitializeComponent();
        _vm = new LoginViewModel(userRepository);
        DataContext = _vm;

        PasswordBox.PasswordChanged += (_, _) => _vm.Password = PasswordBox.Password;
    }

    // 回车 = 点登录（顺手的小体验）
    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _vm.LoginCommand.CanExecute(this))
            _vm.LoginCommand.Execute(this);
    }
}
