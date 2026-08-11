using System.Windows;

namespace IndustrialDAQ.Views;

/// <summary>
/// 改密码弹窗 —— 纯收集输入（两次输一致才算数），由 ViewModel 拿去调仓储
/// </summary>
public partial class ChangePasswordWindow : Window
{
    public string NewPassword { get; private set; } = "";

    public ChangePasswordWindow()
    {
        InitializeComponent();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (NewPasswordBox.Password.Length < 1)
        {
            ErrorText.Text = "密码不能为空";
            return;
        }
        if (NewPasswordBox.Password != ConfirmPasswordBox.Password)
        {
            ErrorText.Text = "两次输入的密码不一致";
            return;
        }

        NewPassword = NewPasswordBox.Password;
        DialogResult = true;
    }
}
