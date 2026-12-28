namespace Monitoring.Api.Features.Auth;

public sealed class LoginAttemptLimiter
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    private readonly object gate = new();
    private readonly Dictionary<string, Bucket> addresses = new();
    private readonly Dictionary<(string Ip, string Login), Bucket> accounts = new();

    public bool TryReserve(string ip, string login, out int retryAfter, out Attempt? attempt)
    {
        lock (gate)
        {
            var now = DateTime.UtcNow;
            RemoveExpired(addresses, now);
            RemoveExpired(accounts, now);

            var accountKey = (ip, login);
            var address = GetBucket(addresses, ip, now);
            if (address.Count >= 20)
            {
                retryAfter = Math.Max(1, (int)Math.Ceiling((address.Expires - now).TotalSeconds));
                attempt = null;
                return false;
            }

            var account = GetBucket(accounts, accountKey, now);

            if (address.Count >= 20 || account.Count >= 5)
            {
                var addressWait = address.Count >= 20 ? address.Expires - now : TimeSpan.Zero;
                var accountWait = account.Count >= 5 ? account.Expires - now : TimeSpan.Zero;
                retryAfter = Math.Max(1, (int)Math.Ceiling(Math.Max(
                    addressWait.TotalSeconds,
                    accountWait.TotalSeconds
                )));
                attempt = null;
                return false;
            }

            address.Count++;
            account.Count++;
            attempt = new Attempt(address, account);
            retryAfter = 0;
            return true;
        }
    }

    public void ReleaseSuccessful(Attempt attempt)
    {
        lock (gate)
        {
            attempt.Address.Count--;
            attempt.Account.Count--;
        }
    }

    private static Bucket GetBucket<TKey>(Dictionary<TKey, Bucket> buckets, TKey key, DateTime now)
        where TKey : notnull
    {
        if (!buckets.TryGetValue(key, out var result))
        {
            result = new Bucket(now + Window);
            buckets.Add(key, result);
        }

        return result;
    }

    private static void RemoveExpired<TKey>(Dictionary<TKey, Bucket> buckets, DateTime now)
        where TKey : notnull
    {
        foreach (var key in buckets.Where(item => item.Value.Expires <= now).Select(item => item.Key).ToArray())
        {
            buckets.Remove(key);
        }
    }

    public sealed class Bucket(DateTime expires)
    {
        public DateTime Expires { get; } = expires;
        public int Count { get; set; }
    }

    public sealed record Attempt(Bucket Address, Bucket Account);
}

