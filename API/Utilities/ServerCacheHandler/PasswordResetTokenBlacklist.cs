using Microsoft.Extensions.Caching.Memory;

namespace CashCanvas.Common.ServerCacheHandler;

public class PasswordResetTokenBlacklist
{
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _expiry = TimeSpan.FromHours(6);

    public PasswordResetTokenBlacklist(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void Blacklist(string jti)
    {
        _cache.Set(jti, true, _expiry);
    }

    public bool IsBlacklisted(string jti)
    {
        return _cache.TryGetValue(jti, out _);
    }
}
