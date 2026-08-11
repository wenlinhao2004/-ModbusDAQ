namespace IndustrialDAQ.Data.Entities;

/// <summary>
/// 用户表 —— 谁可以用这个系统（登录 / 权限控制的基础）
/// </summary>
public class User
{
    public long Id { get; set; }
    public string Username { get; set; } = "";       // 登录名（唯一，不能重名）
    public string Password { get; set; } = "";       // 密码哈希（SHA256，明文不进库）
    public string DisplayName { get; set; } = "";    // 显示名，如 "管理员"
    public string Role { get; set; } = "Operator";   // 角色："Admin" 管理员 / "Operator" 操作员
    public bool IsActive { get; set; } = true;       // 软删除标记：false = 已停用（人走账留）
    public DateTime CreatedAt { get; set; } = DateTime.Now; // 创建时间
}
