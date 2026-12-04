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
        var quotes = new[] { new Quote("First", 100, 25, 3, 12.5m), new Quote("Second", 101, 0, null, 0, 19m) };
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
        Assert.Equal(19m, saved.Quotes[1].Deposit);
        Assert.Equal(new ComparisonSummary(id, "Sample", 2), Assert.Single((await store.RecentAsync(1, CancellationToken.None)).Items));
    }

    [Fact]
    public async Task PaginatesAndDeletesComparisons()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ComparisonDbContext>().UseSqlite(connection).Options;
        await using var context = new ComparisonDbContext(options);
        await ComparisonDatabase.InitializeAsync(context);
        var store = new ComparisonStore(context);
        var token = CancellationToken.None;
        var quote = new Quote("Example", 100, 0, 1, 0);
        int first = await store.SaveAsync("First", [quote], token);
        for (int index = 0; index < 5; index++)
            await store.SaveAsync($"Comparison {index}", [quote], token);

        Assert.Equal(5, (await store.RecentAsync(1, token)).Items.Count);
        Assert.Equal(first, Assert.Single((await store.RecentAsync(2, token)).Items).Id);
        Assert.True(await store.DeleteAsync(first, token));
        Assert.Null(await store.FindAsync(first, token));
        Assert.False(await store.DeleteAsync(first, token));
        Assert.Equal(1, (await store.RecentAsync(2, token)).Number);
    }

    [Fact]
    public async Task ConvertsLegacyPricesToRialOnce()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ComparisonDbContext>().UseSqlite(connection).Options;
        await using var context = new ComparisonDbContext(options);
        await context.Database.ExecuteSqlRawAsync("CREATE TABLE SavedQuote (Price TEXT, Shipping TEXT)");
        await context.Database.ExecuteSqlRawAsync("INSERT INTO SavedQuote VALUES ('101', '7')");
        await ComparisonDatabase.InitializeAsync(context);
        await ComparisonDatabase.InitializeAsync(context);
        await using var query = connection.CreateCommand();
        query.CommandText = "SELECT CAST(Price AS INTEGER) + CAST(Shipping AS INTEGER) FROM SavedQuote";
        Assert.Equal(1080L, await query.ExecuteScalarAsync());
    }

    [Fact]
    public async Task MakesLegacyDeliveryOptionalWithoutLosingExistingQuotes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ComparisonDbContext>().UseSqlite(connection).Options;
        await using var context = new ComparisonDbContext(options);
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Comparisons (Id INTEGER PRIMARY KEY, Title TEXT NOT NULL);
            CREATE TABLE SavedQuote (
                Id INTEGER PRIMARY KEY, Supplier TEXT NOT NULL, Price TEXT NOT NULL, Shipping TEXT NOT NULL,
                DeliveryDays INTEGER NOT NULL, DepositPercent TEXT NOT NULL, FixedDeposit TEXT NULL, SavedComparisonId INTEGER NULL
            );
            INSERT INTO Comparisons VALUES (1, 'Existing');
            INSERT INTO SavedQuote VALUES (1, 'Supplier', '5000', '100', 3, '0', '1000', 1);
            """);
        await ComparisonDatabase.InitializeAsync(context);
        await ComparisonDatabase.InitializeAsync(context);
        var store = new ComparisonStore(context);
        var saved = await store.FindAsync(1, CancellationToken.None);
        Assert.Equal(new Quote("Supplier", 5000, 100, 3, 0, 1000), Assert.Single(saved!.Quotes));

        int id = await store.SaveAsync("New", [new Quote("Supplier", 200, 0, null, 0)], CancellationToken.None);
        var added = await store.FindAsync(id, CancellationToken.None);
        Assert.Null(Assert.Single(added!.Quotes).DeliveryDays);
    }
}
