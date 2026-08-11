using IndustrialDAQ.Data.Entities;

namespace IndustrialDAQ.Services;

/// <summary>
/// 当前登录用户 —— 单机软件同一时刻只有一个人登录，全局唯一用静态类
/// User = 员工档案（数据库里那份）；CurrentUser = 此刻站在门口的那个人（内存里这份）
/// </summary>
public static class CurrentUser
{
    public static string Username { get; private set; } = "";
    public static string DisplayName { get; private set; } = "";
    public static string Role { get; private set; } = "";

    /// <summary>是不是管理员（权限检查用）</summary>
    public static bool IsAdmin => Role == "Admin";

    /// <summary>有没有人登录（启动流程判断用）</summary>
    public static bool IsLoggedIn => Username != "";

    /// <summary>登录成功时调用：把这个人记下来</summary>
    public static void Set(User user)
    {
        Username = user.Username;
        DisplayName = user.DisplayName;
        Role = user.Role;
    }

    /// <summary>登出时调用：清空</summary>
    public static void Clear()
    {
        Username = "";
        DisplayName = "";
        Role = "";
    }
}
