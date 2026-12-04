using Microsoft.EntityFrameworkCore;
using QuoteCompare.Core;

namespace QuoteCompare.Data;

public sealed class ComparisonDbContext(DbContextOptions<ComparisonDbContext> options) : DbContext(options)
{
    public DbSet<SavedComparison> Comparisons => Set<SavedComparison>();
}

public sealed class SavedComparison
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public List<SavedQuote> Quotes { get; set; } = [];
}

public sealed class SavedQuote
{
    public int Id { get; set; }
    public string Supplier { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Shipping { get; set; }
    public int DeliveryDays { get; set; }
    public decimal DepositPercent { get; set; }
}

public sealed class ComparisonStore(ComparisonDbContext database) : IComparisonStore
{
    public async Task<int> SaveAsync(string title, IReadOnlyList<Quote> quotes, CancellationToken cancellationToken)
    {
        var comparison = new SavedComparison
        {
            Title = title,
            Quotes = quotes.Select(quote => new SavedQuote
            {
                Supplier = quote.Supplier,
                Price = quote.Price,
                Shipping = quote.Shipping,
                DeliveryDays = quote.DeliveryDays,
                DepositPercent = quote.DepositPercent
            }).ToList()
        };

        database.Comparisons.Add(comparison);
        await database.SaveChangesAsync(cancellationToken);
        return comparison.Id;
    }

    public async Task<Comparison?> FindAsync(int id, CancellationToken cancellationToken)
    {
        var row = await database.Comparisons.AsNoTracking().Include(item => item.Quotes)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        return row is null ? null : new Comparison(row.Id, row.Title,
            row.Quotes.OrderBy(quote => quote.Id).Select(quote =>
                new Quote(quote.Supplier, quote.Price, quote.Shipping, quote.DeliveryDays, quote.DepositPercent)).ToArray());
    }

    public async Task<IReadOnlyList<ComparisonSummary>> RecentAsync(CancellationToken cancellationToken) =>
        await database.Comparisons.AsNoTracking().OrderByDescending(item => item.Id).Take(12)
            .Select(item => new ComparisonSummary(item.Id, item.Title, item.Quotes.Count))
            .ToListAsync(cancellationToken);
}
