using System.Collections.Concurrent;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace BBP.CORE.API.Utilities
{
    // The real client IP for logging and rate limits (2026-11-22).
    // If the request comes from a Cloudflare edge address, Cloudflare puts the visitor's IP in CF-Connecting-IP.
    // The header is trusted ONLY then; from anywhere else it could be faked to dodge the limit.
    public static class ClientIp
    {
        // Cloudflare's published ranges (https://www.cloudflare.com/ips/, 2026-11). Update if Cloudflare adds ranges;
        // a missing range only means those visitors are limited per Cloudflare edge address instead of per visitor.
        private static readonly IPNetwork[] _cloudflare = new[]
        {
            "173.245.48.0/20", "103.21.244.0/22", "103.22.200.0/22", "103.31.4.0/22", "141.101.64.0/18",
            "108.162.192.0/18", "190.93.240.0/20", "188.114.96.0/20", "197.234.240.0/22", "198.41.128.0/17",
            "162.158.0.0/15", "104.16.0.0/13", "104.24.0.0/14", "172.64.0.0/13", "131.0.72.0/22",
            "2400:cb00::/32", "2606:4700::/32", "2803:f800::/32", "2405:b500::/32", "2405:8100::/32",
            "2a06:98c0::/29", "2c0f:f248::/32"
        }.Select(IPNetwork.Parse).ToArray();

        public static bool IsCloudflare(IPAddress? ip)
        {
            if (ip == null) return false;
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            foreach (IPNetwork n in _cloudflare)
            {
                if (n.Contains(ip)) return true;
            }
            return false;
        }

        // Loopback, RFC1918 (10/8, 172.16/12, 192.168/16), link-local, IPv6 unique-local.
        public static bool IsPrivate(IPAddress? ip)
        {
            if (ip == null) return true;
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
            if (IPAddress.IsLoopback(ip)) return true;
            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                byte[] b = ip.GetAddressBytes();
                return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168)
                    || (b[0] == 169 && b[1] == 254);
            }
            return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || (ip.GetAddressBytes()[0] & 0xFE) == 0xFC;
        }

        public static string Get(HttpContext ctx)
        {
            IPAddress? remote = ctx.Connection.RemoteIpAddress;
            if (remote != null && remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();
            if (IsCloudflare(remote))
            {
                string sCf = ctx.Request.Headers["CF-Connecting-IP"].ToString().Trim();
                if (IPAddress.TryParse(sCf, out IPAddress? cf))
                {
                    return cf.ToString();
                }
            }
            // (2026-11-22) When the API sits behind a NAT router, every forwarded request arrives from the router's LAN
            // address, not the visitor's. If the hop in front of us is on our own network and adds
            // X-Forwarded-For (a reverse proxy), the right-most public address in it is the visitor. Only trusted from a
            // private hop: from the internet the header could be anything.
            if (IsPrivate(remote))
            {
                string sXff = ctx.Request.Headers["X-Forwarded-For"].ToString();
                string[] v = sXff.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (int i = v.Length - 1; i >= 0; i--)
                {
                    if (IPAddress.TryParse(v[i], out IPAddress? x) && !IsPrivate(x))
                    {
                        return x.ToString();
                    }
                }
            }
            return remote?.ToString() ?? "unknown";
        }

        // True when we could NOT see the visitor's address (only our own router / proxy). The rate limit skips these,
        // otherwise every visitor would share one allowance.
        public static bool IsUnknownVisitor(string sIp)
        {
            return !IPAddress.TryParse(sIp, out IPAddress? ip) || IsPrivate(ip);
        }

        // For the Drive log: shows what the hop in front of us sent, so we can tell a plain NAT router from a proxy.
        public static string Describe(HttpContext ctx)
        {
            string sIp = Get(ctx);
            if (!IsUnknownVisitor(sIp)) return sIp;
            string sXff = ctx.Request.Headers["X-Forwarded-For"].ToString();
            return sIp + " (private hop, not rate limited" + (String.IsNullOrEmpty(sXff) ? ", no X-Forwarded-For)" : ", X-Forwarded-For=" + sXff + ")");
        }
    }

    // Per-IP limit on the public BBPDrive download routes (2026-11-22, Rob saw the same JPEGs pulled over and over).
    // bms.conf "drivelimitperminute" (default 60) requests per IP per minute; over that -> HTTP 429.
    public static class DriveRateLimit
    {
        public const string PolicyName = "drive";
        // (2026-11-23) api/pin/getdata: anonymous image/file fetch (NFT pictures, profile avatars). A page can show
        // many images at once, so its own, higher limit: bms.conf "pinlimitperminute" (default 300).
        public const string PinPolicyName = "pin";
        private static readonly ConcurrentDictionary<string, DateTime> _lastLogged = new ConcurrentDictionary<string, DateTime>();

        private static int ConfInt(string sKey, int nDefault)
        {
            int n = (int)BMSCommon.Common.GetDouble(BMSCommon.Common.GetConfigKeyValue(sKey));
            return n > 0 ? n : nDefault;
        }

        public static int PerMinute()
        {
            return ConfInt("drivelimitperminute", 60);
        }

        public static int PinPerMinute()
        {
            return ConfInt("pinlimitperminute", 300);
        }

        private static RateLimitPartition<string> PerIp(HttpContext ctx, string sPolicy, int nLimit)
        {
            string sIp = ClientIp.Get(ctx);
            // Can't see the visitor (only our router/proxy): don't limit, or everyone would share one allowance.
            if (ClientIp.IsUnknownVisitor(sIp))
            {
                return RateLimitPartition.GetNoLimiter("private");
            }
            // Partition key includes the policy so Drive and pin hits are counted separately.
            return RateLimitPartition.GetFixedWindowLimiter(sPolicy + "|" + sIp,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = nLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        }

        public static void Add(IServiceCollection services)
        {
            int nLimit = PerMinute();
            int nPinLimit = PinPerMinute();
            services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.AddPolicy(PolicyName, ctx => PerIp(ctx, PolicyName, nLimit));
                o.AddPolicy(PinPolicyName, ctx => PerIp(ctx, PinPolicyName, nPinLimit));
                o.OnRejected = (ctx, token) =>
                {
                    // Log each throttled IP at most once a minute (an attack would otherwise flood the log).
                    string sIp = ClientIp.Get(ctx.HttpContext);
                    bool fPin = ctx.HttpContext.Request.Path.StartsWithSegments("/api/pin", StringComparison.OrdinalIgnoreCase);
                    string sTag = fPin ? "PIN" : "BBPDRIVE";
                    string sKey = sTag + "|" + sIp;
                    DateTime now = DateTime.UtcNow;
                    DateTime last = _lastLogged.GetOrAdd(sKey, DateTime.MinValue);
                    if ((now - last).TotalSeconds >= 60)
                    {
                        _lastLogged[sKey] = now;
                        BMSCommon.Common.Log(sTag + "::RATE_LIMITED::" + sIp + " (" + (fPin ? nPinLimit : nLimit) + "/min) " + ctx.HttpContext.Request.Path);
                    }
                    if (_lastLogged.Count > 10000) _lastLogged.Clear();
                    ctx.HttpContext.Response.Headers["Retry-After"] = "60";
                    return ValueTask.CompletedTask;
                };
            });
        }
    }
}
