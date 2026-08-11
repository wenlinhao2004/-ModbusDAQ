using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Data.Repositories;
using IndustrialDAQ.Models;
using IndustrialDAQ.Services;
using IndustrialDAQ.Views;

namespace IndustrialDAQ.ViewModels;

/// <summary>
/// 用户管理窗口 —— 管理员的"人事档案室"（微概念⑥）
/// 新增 / 改密码 / 删除（软删除：人走账留）
/// </summary>
public partial class UserManagementViewModel : ObservableObject
{
    private readonly IUserRepository _userRepository;

    public ObservableCollection<UserItem> Users { get; } = new();

    [ObservableProperty] private UserItem? _selectedUser;
    [ObservableProperty] private string _statusMessage = "";

    public UserManagementViewModel(IUserRepository userRepository)
    {
        _userRepository = userRepository;
        _ = LoadAsync();
    }

    /// <summary>整本花名册搬过来</summary>
    private async Task LoadAsync()
    {
        var list = await _userRepository.GetAllAsync();
        Users.Clear();
        foreach (var u in list) Users.Add(UserItem.From(u));
    }

    [RelayCommand]
    private async Task AddUser(Window owner)
    {
        var dialog = new AddUserWindow { Owner = owner };
        if (dialog.ShowDialog() != true) return;

        if (await _userRepository.UsernameExistsAsync(dialog.Username))
        {
            StatusMessage = $"用户名 {dialog.Username} 已存在";
            return;
        }

        await _userRepository.AddAsync(new User
        {
            Username = dialog.Username,
            Password = dialog.Password,   // 明文进来，仓储内部自动转哈希
            DisplayName = dialog.DisplayName,
            Role = dialog.Role
        });
        await LoadAsync();
        StatusMessage = $"已添加用户 {dialog.Username}";
    }

    [RelayCommand]
    private async Task ChangePassword(Window owner)
    {
        if (SelectedUser == null) { StatusMessage = "请先选择用户"; return; }

        var dialog = new ChangePasswordWindow { Owner = owner };
        if (dialog.ShowDialog() != true) return;

        await _userRepository.UpdatePasswordAsync(SelectedUser.Id, dialog.NewPassword);
        StatusMessage = $"已修改 {SelectedUser.Username} 的密码";
    }

    [RelayCommand]
    private async Task DeleteUser()
    {
        if (SelectedUser == null) { StatusMessage = "请先选择用户"; return; }
        if (SelectedUser.Username == CurrentUser.Username)
        {
            StatusMessage = "不能删除自己";
            return;
        }

        var result = MessageBox.Show($"确定要停用用户 {SelectedUser.Username} 吗？\n历史操作记录会保留。",
            "删除用户", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        await _userRepository.DeleteAsync(SelectedUser.Id); // 软删除：IsActive = false
        await LoadAsync();
        StatusMessage = $"已停用 {SelectedUser.Username}（记录保留，登录不进去）";
    }
}
