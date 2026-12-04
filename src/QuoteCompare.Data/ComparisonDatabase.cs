using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace QuoteCompare.Data;

public static class ComparisonDatabase
{
    public static async Task InitializeAsync(ComparisonDbContext database)
    {
        await database.Database.EnsureCreatedAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();
        await using var check = database.Database.GetDbConnection().CreateCommand();
        check.Transaction = transaction.GetDbTransaction();
        check.CommandText = "SELECT COUNT(*) FROM pragma_table_info('SavedQuote') WHERE name = 'FixedDeposit'";
        if (Convert.ToInt64(await check.ExecuteScalarAsync()) == 0)
        {
            // The first version stored whole-toman amounts. Change schema and units in one transaction.
            await database.Database.ExecuteSqlRawAsync("ALTER TABLE SavedQuote ADD COLUMN FixedDeposit TEXT NULL");
            await database.Database.ExecuteSqlRawAsync(
                "UPDATE SavedQuote SET Price = CAST(Price AS INTEGER) * 10, Shipping = CAST(Shipping AS INTEGER) * 10");
        }

        await transaction.CommitAsync();
    }
}
