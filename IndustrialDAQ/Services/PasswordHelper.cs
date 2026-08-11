using System.Security.Cryptography;
using System.Text;

namespace IndustrialDAQ.Services;

/// <summary>
/// 密码哈希 —— 明文密码一律不进数据库，只存哈希
/// SHA256 单向不可逆：拖库也拿不到原文，只能拿哈希去撞
/// </summary>
public static class PasswordHelper
{
    /// <summary>把明文密码转成 SHA256 十六进制哈希（单向，不可逆）</summary>
    public static string Hash(string plainPassword)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>验证：明文算一次哈希，和库里存的哈希比对</summary>
    public static bool Verify(string plainPassword, string storedHash)
        => Hash(plainPassword).Equals(storedHash, StringComparison.OrdinalIgnoreCase);
}
