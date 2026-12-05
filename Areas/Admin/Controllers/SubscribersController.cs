using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechZone.Interfaces;
using TechZone.Models;
using TechZone.ViewModels.Admin;

namespace TechZone.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = AdminDefaults.AdminRoleName)]
    public class SubscribersController : Controller
    {
        private const int PageSize = 20;

        private readonly INewsletterService _newsletterService;

        public SubscribersController(INewsletterService newsletterService)
        {
            _newsletterService = newsletterService;
        }

        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            ViewData["Title"] = "Abonnés e-mail";
            ViewData["AdminSubtitle"] = "Consultez les personnes inscrites à la newsletter";

            var model = new AdminSubscriberListViewModel
            {
                Search = search,
                Subscribers = await _newsletterService.GetSubscribersAsync(search, page, PageSize)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var removed = await _newsletterService.DeleteAsync(id);

            TempData[removed ? "AdminSuccess" : "AdminError"] = removed
                ? "L'abonné a été supprimé."
                : "Abonné introuvable.";

            return RedirectToAction(nameof(Index));
        }
    }
}
