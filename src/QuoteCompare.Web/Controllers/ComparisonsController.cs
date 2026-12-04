using Microsoft.AspNetCore.Mvc;
using QuoteCompare.Core;
using QuoteCompare.Web.Models;

namespace QuoteCompare.Web.Controllers;

public sealed class ComparisonsController(IComparisonStore store) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
    {
        ViewData["Recent"] = await store.RecentAsync(page, cancellationToken);
        return View(ComparisonForm.Blank());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ComparisonForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Recent"] = await store.RecentAsync(1, cancellationToken);
            return View("Index", form);
        }

        int id = await store.SaveAsync(form.Title.Trim(), form.ToQuotes(), cancellationToken);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int page, CancellationToken cancellationToken)
    {
        bool deleted = await store.DeleteAsync(id, cancellationToken);
        TempData["Notice"] = deleted ? "مقایسه حذف شد." : "این مقایسه پیدا نشد.";
        return RedirectToAction(nameof(Index), new { page });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var comparison = await store.FindAsync(id, cancellationToken);
        return comparison is null ? NotFound() : View(comparison);
    }
}
