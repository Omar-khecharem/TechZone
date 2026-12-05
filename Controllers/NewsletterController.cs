using System.Net.Mail;
using Microsoft.AspNetCore.Mvc;
using TechZone.Interfaces;

namespace TechZone.Controllers
{
    public class NewsletterController : Controller
    {
        private readonly INewsletterService _newsletterService;

        public NewsletterController(INewsletterService newsletterService)
        {
            _newsletterService = newsletterService;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Subscribe(string? email, string? source)
        {
            var normalized = (email ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(normalized) || !MailAddress.TryCreate(normalized, out _))
            {
                return Respond(false, "Merci de saisir une adresse e-mail valide.");
            }

            try
            {
                await _newsletterService.SubscribeAsync(
                    normalized,
                    string.IsNullOrWhiteSpace(source) ? "home-newsletter" : source,
                    ResolveIpAddress(),
                    Request.Headers.UserAgent.ToString());
            }
            catch (ArgumentException)
            {
                return Respond(false, "Merci de saisir une adresse e-mail valide.");
            }

            return Respond(true, "Merci ! Vous êtes bien inscrit à la newsletter TechZone.");
        }

        private IActionResult Respond(bool success, string message)
        {
            if (string.Equals(
                    Request.Headers["X-Requested-With"].ToString(),
                    "XMLHttpRequest",
                    StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success, message });
            }

            TempData[success ? "NewsletterSuccess" : "NewsletterError"] = message;

            return RedirectToAction("Index", "Home");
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
