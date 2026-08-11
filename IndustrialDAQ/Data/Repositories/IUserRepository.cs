using IndustrialDAQ.Data.Entities;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 用户仓储接口 —— 登录验证 + 用户管理（增/改密码/删）
/// </summary>
public interface IUserRepository
{
    /// <summary>登录验证：账号密码对得上（且未停用）返回用户，否则 null</summary>
    Task<User?> LoginAsync(string username, string password);

    /// <summary>查全部用户（用户管理页用）</summary>
    Task<List<User>> GetAllAsync();

    /// <summary>新增用户（密码自动转哈希入库）</summary>
    Task AddAsync(User user);

    /// <summary>改密码（只存新哈希）</summary>
    Task UpdatePasswordAsync(long id, string newPassword);

    /// <summary>删除用户（软删除：IsActive = false，人走账留）</summary>
    Task DeleteAsync(long id);

    /// <summary>用户名重名检查（登录名唯一）</summary>
    Task<bool> UsernameExistsAsync(string username);
}
