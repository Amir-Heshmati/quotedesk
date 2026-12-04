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
    public int? DeliveryDays { get; set; }
    public decimal DepositPercent { get; set; }
    public decimal? FixedDeposit { get; set; }
}

public sealed class ComparisonStore(ComparisonDbContext database) : IComparisonStore
{
    private const int PageSize = 5;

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
                DepositPercent = quote.DepositPercent,
                FixedDeposit = quote.FixedDeposit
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
                new Quote(quote.Supplier, quote.Price, quote.Shipping, quote.DeliveryDays, quote.DepositPercent, quote.FixedDeposit)).ToArray());
    }

    public async Task<ComparisonPage> RecentAsync(int page, CancellationToken cancellationToken)
    {
        int count = await database.Comparisons.CountAsync(cancellationToken);
        int totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        int number = Math.Clamp(page, 1, totalPages);
        var items = await database.Comparisons.AsNoTracking().OrderByDescending(item => item.Id)
            .Skip((number - 1) * PageSize).Take(PageSize)
            .Select(item => new ComparisonSummary(item.Id, item.Title, item.Quotes.Count))
            .ToListAsync(cancellationToken);
        return new ComparisonPage(items, number, totalPages);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var item = await database.Comparisons.Include(comparison => comparison.Quotes)
            .SingleOrDefaultAsync(comparison => comparison.Id == id, cancellationToken);
        if (item is null) return false;

        database.RemoveRange(item.Quotes);
        database.Comparisons.Remove(item);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
