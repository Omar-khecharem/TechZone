using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechZone.Application.Dtos.Admin;

namespace TechZone.Areas.Admin.Controllers.Visitors
{
    [Area("Admin")]
    [Authorize(Roles = AdminDefaults.AdminRoleName)]
    public class VisitorsController : Controller
    {
        private const int PageSize = 25;

        private readonly IVisitorService _visitorService;

        public VisitorsController(IVisitorService visitorService)
        {
            _visitorService = visitorService;
        }

        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            ViewData["Title"] = "Visiteurs";
            ViewData["AdminSubtitle"] = "Suivez les visites, les appareils et les consentements cookies";

            var model = new AdminVisitorListViewModel
            {
                Search = search,
                Visitors = await _visitorService.GetVisitorsAsync(search, page, PageSize),
                Stats = await _visitorService.GetStatsAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAll()
        {
            var removed = await _visitorService.DeleteAllAsync();

            TempData[removed > 0 ? "AdminSuccess" : "AdminError"] = removed > 0
                ? $"L'historique des visites a été supprimé ({removed} visite(s))."
                : "Aucun historique de visite à supprimer.";

            return RedirectToAction(nameof(Index));
        }
    }
}
