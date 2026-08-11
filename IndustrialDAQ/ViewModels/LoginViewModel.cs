using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialDAQ.Data.Repositories;
using IndustrialDAQ.Services;

namespace IndustrialDAQ.ViewModels;

/// <summary>
/// 登录窗口 —— 门禁（微概念⑤）
/// 成功：CurrentUser.Set 记住是谁 + DialogResult = true 放行（WPF 自动关窗）
/// 失败：红字提示，窗口不关，让你重试
/// </summary>
public partial class LoginViewModel : ObservableObject
{
    private readonly IUserRepository _userRepository;

    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _errorMessage = "";

    public LoginViewModel(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    [RelayCommand]
    private async Task Login(Window loginWindow)
    {
        ErrorMessage = "";
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "请输入用户名和密码";
            return;
        }

        // 仓储验证：账号 + 哈希比对（微概念③）
        var user = await _userRepository.LoginAsync(Username.Trim(), Password);
        if (user == null)
        {
            ErrorMessage = "用户名或密码错误"; // 不关窗，让你重试
            return;
        }

        CurrentUser.Set(user);                     // 记住是谁进来了（微概念④）
        loginWindow.DialogResult = true;           // 暗号：放行（设 true 后 WPF 自动关窗）
    }

    [RelayCommand]
    private void Cancel(Window loginWindow)
    {
        loginWindow.DialogResult = false;          // 暗号：拒绝，程序退出
    }
}
