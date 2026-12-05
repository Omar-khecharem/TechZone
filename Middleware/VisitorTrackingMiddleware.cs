using System.Security.Claims;
using TechZone.Interfaces;
using TechZone.Models;

namespace TechZone.Middleware
{
    public class VisitorTrackingMiddleware
    {
        public const string VisitorCookieName = "tz_vid";

        private readonly RequestDelegate _next;

        public VisitorTrackingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(
            HttpContext context,
            IVisitorService visitorService,
            ILogger<VisitorTrackingMiddleware> logger)
        {
            if (!ShouldTrack(context))
            {
                await _next(context);
                return;
            }

            var visitorId = context.Request.Cookies[VisitorCookieName];

            if (string.IsNullOrWhiteSpace(visitorId) || visitorId.Length > 64)
            {
                visitorId = Guid.NewGuid().ToString("N");

                context.Response.Cookies.Append(VisitorCookieName, visitorId, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = false,
                    SameSite = SameSiteMode.Lax,
                    Secure = context.Request.IsHttps,
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    Path = "/"
                });
            }

            await _next(context);

            if (context.Response.StatusCode is < 200 or >= 400)
            {
                return;
            }

            var contentType = context.Response.ContentType;

            if (contentType is null ||
                !contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                var userAgent = context.Request.Headers.UserAgent.ToString();

                var visit = new SiteVisit
                {
                    VisitorId = visitorId,
                    IpAddress = Truncate(ResolveIpAddress(context), 64),
                    UserAgent = Truncate(userAgent, 1024),
                    Path = Truncate(context.Request.Path + context.Request.QueryString.ToString(), 1024),
                    Referrer = Truncate(context.Request.Headers.Referer.ToString(), 1024),
                    Language = Truncate(context.Request.Headers.AcceptLanguage.ToString(), 128),
                    Country = Truncate(ResolveCountry(context), 8),
                    DeviceType = Truncate(ResolveDevice(userAgent), 32),
                    Browser = Truncate(ResolveBrowser(userAgent), 64),
                    Platform = Truncate(ResolvePlatform(userAgent), 64),
                    SessionId = Truncate(context.Session?.Id, 128),
                    UserId = Truncate(context.User.FindFirstValue(ClaimTypes.NameIdentifier), 450),
                    IsAuthenticated = context.User.Identity?.IsAuthenticated == true,
                    VisitedAt = DateTime.UtcNow
                };

                await visitorService.TrackVisitAsync(visit, context.RequestAborted);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Impossible d'enregistrer la visite du site.");
            }
        }

        private static bool ShouldTrack(HttpContext context)
        {
            if (!HttpMethods.IsGet(context.Request.Method))
            {
                return false;
            }

            var path = context.Request.Path.Value ?? string.Empty;

            if (path.StartsWith("/admin", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/js", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/images", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/uploads", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/_framework", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return !Path.HasExtension(path);
        }

        private static string? ResolveIpAddress(HttpContext context)
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();

            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var first = forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(first))
                {
                    return first.Trim();
                }
            }

            return context.Connection.RemoteIpAddress?.ToString();
        }

        private static string? ResolveCountry(HttpContext context)
        {
            var country = context.Request.Headers["CF-IPCountry"].ToString();

            if (!string.IsNullOrWhiteSpace(country))
            {
                return country.Trim();
            }

            var header = context.Request.Headers["X-Country-Code"].ToString();

            return string.IsNullOrWhiteSpace(header) ? null : header.Trim();
        }

        private static string ResolveDevice(string userAgent)
        {
            var ua = userAgent.ToLowerInvariant();

            if (ua.Contains("ipad") || ua.Contains("tablet"))
            {
                return "Tablette";
            }

            if (ua.Contains("mobile") || ua.Contains("android") || ua.Contains("iphone"))
            {
                return "Mobile";
            }

            return "Ordinateur";
        }

        private static string ResolveBrowser(string userAgent)
        {
            var ua = userAgent.ToLowerInvariant();

            if (ua.Contains("edg/") || ua.Contains("edgios") || ua.Contains("edga"))
            {
                return "Edge";
            }

            if (ua.Contains("opr/") || ua.Contains("opera"))
            {
                return "Opera";
            }

            if (ua.Contains("samsungbrowser"))
            {
                return "Samsung Internet";
            }

            if (ua.Contains("firefox") || ua.Contains("fxios"))
            {
                return "Firefox";
            }

            if (ua.Contains("chrome") || ua.Contains("crios"))
            {
                return "Chrome";
            }

            if (ua.Contains("safari"))
            {
                return "Safari";
            }

            return "Autre";
        }

        private static string ResolvePlatform(string userAgent)
        {
            var ua = userAgent.ToLowerInvariant();

            if (ua.Contains("windows"))
            {
                return "Windows";
            }

            if (ua.Contains("android"))
            {
                return "Android";
            }

            if (ua.Contains("iphone") || ua.Contains("ipad") || ua.Contains("ipod"))
            {
                return "iOS";
            }

            if (ua.Contains("mac os") || ua.Contains("macintosh"))
            {
                return "macOS";
            }

            if (ua.Contains("linux"))
            {
                return "Linux";
            }

            return "Autre";
        }

        private static string? Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();

            return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
        }
    }
}
