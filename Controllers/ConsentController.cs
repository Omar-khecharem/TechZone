using Microsoft.AspNetCore.Mvc;
using TechZone.Interfaces;
using TechZone.Middleware;
using TechZone.Models;

namespace TechZone.Controllers
{
    public class ConsentController : Controller
    {
        private readonly IVisitorService _visitorService;

        public ConsentController(IVisitorService visitorService)
        {
            _visitorService = visitorService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(
            bool necessary,
            bool analytics,
            bool marketing,
            bool preferences,
            string? version)
        {
            var visitorId = Request.Cookies[VisitorTrackingMiddleware.VisitorCookieName];

            if (string.IsNullOrWhiteSpace(visitorId) || visitorId.Length > 64)
            {
                visitorId = Guid.NewGuid().ToString("N");

                Response.Cookies.Append(VisitorTrackingMiddleware.VisitorCookieName, visitorId, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = false,
                    SameSite = SameSiteMode.Lax,
                    Secure = Request.IsHttps,
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    Path = "/"
                });
            }

            var consent = new CookieConsentRecord
            {
                VisitorId = visitorId,
                Necessary = true,
                Analytics = analytics,
                Marketing = marketing,
                Preferences = preferences,
                Version = string.IsNullOrWhiteSpace(version) ? "1.0" : version.Trim(),
                IpAddress = ResolveIpAddress(),
                UserAgent = Request.Headers.UserAgent.ToString()
            };

            await _visitorService.SaveConsentAsync(consent);

            return Json(new { success = true });
        }

        private string? ResolveIpAddress()
        {
            var forwarded = Request.Headers["X-Forwarded-For"].ToString();

            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var first = forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(first))
                {
                    return first.Trim();
                }
            }

            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }
    }
}
