namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 用户表 —— 谁可以用这个系统（登录 / 权限控制的基础）
/// </summary>
public class User
{
    public long Id { get; set; }
    public string Username { get; set; } = "";    // 登录名（唯一，不能重名）
    public string Password { get; set; } = "";    // 密码（学习阶段先存明文，正式系统必须存哈希）
    public string DisplayName { get; set; } = ""; // 显示名，如 "管理员"
    public DateTime CreatedAt { get; set; } = DateTime.Now; // 创建时间
}
