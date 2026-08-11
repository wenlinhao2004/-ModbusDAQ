using System.Windows;
using IndustrialDAQ.Data.Repositories;
using IndustrialDAQ.ViewModels;

namespace IndustrialDAQ.Views;

/// <summary>
/// 用户管理窗口 code-behind —— 组装 ViewModel（从 MainViewModel 传入仓储）
/// </summary>
public partial class UserManagementWindow : Window
{
    public UserManagementWindow(IUserRepository userRepository)
    {
        InitializeComponent();
        DataContext = new UserManagementViewModel(userRepository);
    }
}
