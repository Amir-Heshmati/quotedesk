namespace QuoteCompare.Core;

public sealed record Quote(string Supplier, decimal Price, decimal Shipping, int? DeliveryDays, decimal DepositPercent, decimal? FixedDeposit = null)
{
    public decimal Total => Price + Shipping;

    // Round percentage-based payments at the payment boundary to a whole rial.
    public decimal Deposit => FixedDeposit ?? Math.Round(Total * DepositPercent / 100, 0, MidpointRounding.AwayFromZero);
}

public sealed record Comparison(int Id, string Title, IReadOnlyList<Quote> Quotes);

public sealed record ComparisonSummary(int Id, string Title, int QuoteCount);

public sealed record ComparisonPage(IReadOnlyList<ComparisonSummary> Items, int Number, int TotalPages);

public interface IComparisonStore
{
    Task<int> SaveAsync(string title, IReadOnlyList<Quote> quotes, CancellationToken cancellationToken);
    Task<Comparison?> FindAsync(int id, CancellationToken cancellationToken);
    Task<ComparisonPage> RecentAsync(int page, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
