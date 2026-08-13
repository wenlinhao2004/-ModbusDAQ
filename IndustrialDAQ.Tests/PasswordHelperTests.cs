using IndustrialDAQ.Services;

namespace IndustrialDAQ.Tests;

public class PasswordHelperTests
{
    [Fact]
    public void 相同明文_哈希必须一致()
    {
        // SHA256 是确定性算法:同输入必须同输出,否则登录永远对不上
        var h1 = PasswordHelper.Hash("admin123");
        var h2 = PasswordHelper.Hash("admin123");
        Assert.Equal(h1, h2);
    }

    [Fact]
    public void 不同明文_哈希必须不同()
    {
        Assert.NotEqual(PasswordHelper.Hash("admin123"), PasswordHelper.Hash("admin124"));
    }

    [Fact]
    public void 哈希是64位小写十六进制()
    {
        // SHA256 输出固定 256 位 = 64 个十六进制字符;统一小写方便存库比较
        var hash = PasswordHelper.Hash("admin123");
        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void 正确密码_验证通过()
    {
        var storedHash = PasswordHelper.Hash("admin123");
        Assert.True(PasswordHelper.Verify("admin123", storedHash));
    }

    [Fact]
    public void 错误密码_验证失败()
    {
        var storedHash = PasswordHelper.Hash("admin123");
        Assert.False(PasswordHelper.Verify("admin124", storedHash));
    }

    [Fact]
    public void 库中哈希被转成大写_验证也能通过()
    {
        // 密码本身大小写敏感(ADMIN123 ≠ admin123,哈希完全不同,这是对的)
        // OrdinalIgnoreCase 的用处是:库里哈希被工具转成大写时,验证不误杀
        var storedHash = PasswordHelper.Hash("admin123").ToUpperInvariant();
        Assert.True(PasswordHelper.Verify("admin123", storedHash));
    }
}
