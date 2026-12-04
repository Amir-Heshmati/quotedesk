using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuoteCompare.Core;
using QuoteCompare.Data;

namespace QuoteCompare.Tests;

public sealed class ComparisonTests
{
    [Theory]
    [InlineData(960, 80, 30, 1040, 312)]
    [InlineData(101, 0, 50, 101, 51)]
    [InlineData(55, 20, 0, 75, 0)]
    public void ComputesDeliveredCostAndRoundedDeposit(int price, int shipping, int percent, int total, int deposit)
    {
        var quote = new Quote("Supplier", price, shipping, 3, percent);
        Assert.Equal((decimal)total, quote.Total);
        Assert.Equal((decimal)deposit, quote.Deposit);
    }

    [Fact]
    public async Task PersistsComparisonAndExactMonetaryValues()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ComparisonDbContext>().UseSqlite(connection).Options;
        var quotes = new[] { new Quote("First", 100, 25, 3, 12.5m), new Quote("Second", 101, 0, 8, 0) };
        int id;
        await using (var context = new ComparisonDbContext(options))
        {
            await context.Database.EnsureCreatedAsync();
            id = await new ComparisonStore(context).SaveAsync("Sample", quotes, CancellationToken.None);
        }

        await using var readContext = new ComparisonDbContext(options);
        var store = new ComparisonStore(readContext);
        var saved = await store.FindAsync(id, CancellationToken.None);
        Assert.NotNull(saved);
        Assert.Equal(quotes, saved.Quotes);
        Assert.Equal(new ComparisonSummary(id, "Sample", 2), Assert.Single(await store.RecentAsync(CancellationToken.None)));
    }
}
