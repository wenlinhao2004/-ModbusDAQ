using IndustrialDAQ.Data.Entities;
using IndustrialDAQ.Services;
using Microsoft.EntityFrameworkCore;

namespace IndustrialDAQ.Data.Repositories;

/// <summary>
/// 用户仓储 —— EF Core + SQL Server 实现
/// </summary>
public class UserRepository : IUserRepository
{
    public async Task<User?> LoginAsync(string username, string password)
    {
        using var db = new AppDbContext();
        // 只看"没停用"的用户；停用的人登录不进去（软删除的收口）
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);
        if (user == null) return null;

        // 密码比对：库里存的是哈希，明文算一次再比（微概念③）
        return PasswordHelper.Verify(password, user.Password) ? user : null;
    }

    public async Task<List<User>> GetAllAsync()
    {
        using var db = new AppDbContext();
        return await db.Users.AsNoTracking().ToListAsync();
    }

    public async Task AddAsync(User user)
    {
        using var db = new AppDbContext();
        user.Password = PasswordHelper.Hash(user.Password); // 只存哈希，明文不留库
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    public async Task UpdatePasswordAsync(long id, string newPassword)
    {
        using var db = new AppDbContext();
        var user = await db.Users.FindAsync(id);
        if (user != null)
        {
            user.Password = PasswordHelper.Hash(newPassword);
            await db.SaveChangesAsync();
        }
    }

    public async Task DeleteAsync(long id)
    {
        using var db = new AppDbContext();
        var user = await db.Users.FindAsync(id);
        if (user != null)
        {
            user.IsActive = false; // 软删除：人走账留，历史日志还能追溯（微概念⑥）
            await db.SaveChangesAsync();
        }
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        using var db = new AppDbContext();
        return await db.Users.AnyAsync(u => u.Username == username);
    }
}
