using Microsoft.AspNetCore.Mvc;
using QuoteCompare.Core;
using QuoteCompare.Web.Models;

namespace QuoteCompare.Web.Controllers;

public sealed class ComparisonsController(IComparisonStore store) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(bool sample, CancellationToken cancellationToken)
    {
        ViewData["Recent"] = await store.RecentAsync(cancellationToken);
        return View(sample ? ComparisonForm.Sample() : ComparisonForm.Blank());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ComparisonForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["Recent"] = await store.RecentAsync(cancellationToken);
            return View("Index", form);
        }

        int id = await store.SaveAsync(form.Title.Trim(), form.ToQuotes(), cancellationToken);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var comparison = await store.FindAsync(id, cancellationToken);
        return comparison is null ? NotFound() : View(comparison);
    }
}
