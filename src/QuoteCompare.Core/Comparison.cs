namespace QuoteCompare.Core;

public sealed record Quote(string Supplier, decimal Price, decimal Shipping, int DeliveryDays, decimal DepositPercent)
{
    public decimal Total => Price + Shipping;

    // Round at the payment boundary to a whole toman.
    public decimal Deposit => Math.Round(Total * DepositPercent / 100, 0, MidpointRounding.AwayFromZero);
}

public sealed record Comparison(int Id, string Title, IReadOnlyList<Quote> Quotes);

public sealed record ComparisonSummary(int Id, string Title, int QuoteCount);

public interface IComparisonStore
{
    Task<int> SaveAsync(string title, IReadOnlyList<Quote> quotes, CancellationToken cancellationToken);
    Task<Comparison?> FindAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ComparisonSummary>> RecentAsync(CancellationToken cancellationToken);
}
