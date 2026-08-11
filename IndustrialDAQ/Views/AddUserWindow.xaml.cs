using System.Windows;

namespace IndustrialDAQ.Views;

/// <summary>
/// 新增用户弹窗 —— 纯收集输入，不碰数据库
/// 校验通过后把数据放在公开属性上，由 UserManagementViewModel 拿去调仓储
/// </summary>
public partial class AddUserWindow : Window
{
    public string Username { get; private set; } = "";
    public string DisplayName { get; private set; } = "";
    public string Password { get; private set; } = "";
    public string Role { get; private set; } = "Operator";

    public AddUserWindow()
    {
        InitializeComponent();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(UsernameBox.Text))
        {
            ErrorText.Text = "用户名不能为空";
            return;
        }
        if (PasswordBox.Password.Length < 1)
        {
            ErrorText.Text = "密码不能为空";
            return;
        }

        Username = UsernameBox.Text.Trim();
        DisplayName = string.IsNullOrWhiteSpace(DisplayNameBox.Text) ? Username : DisplayNameBox.Text.Trim();
        Password = PasswordBox.Password;
        Role = RoleBox.SelectedIndex == 1 ? "Admin" : "Operator";

        DialogResult = true;
    }
}
