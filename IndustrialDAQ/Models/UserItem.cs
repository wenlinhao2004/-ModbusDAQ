using IndustrialDAQ.Data.Entities;

namespace IndustrialDAQ.Models;

/// <summary>
/// 用户界面模型 —— 用户管理页 DataGrid 的一行
/// 数据库实体 User 不直接绑 UI（跟 AlarmItem 一样的拆家规矩：实体管库，模型管界面）
/// </summary>
public class UserItem
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; } = true;

    /// <summary>角色显示文本："Admin" → 管理员</summary>
    public string RoleText => Role == "Admin" ? "管理员" : "操作员";

    /// <summary>状态显示文本：软删除后显示"已停用"</summary>
    public string StatusText => IsActive ? "正常" : "已停用";

    public string CreatedAtText { get; set; } = "";

    public static UserItem From(User u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        DisplayName = u.DisplayName,
        Role = u.Role,
        IsActive = u.IsActive,
        CreatedAtText = u.CreatedAt.ToString("yyyy-MM-dd")
    };
}
