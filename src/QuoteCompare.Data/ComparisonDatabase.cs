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

        check.CommandText = "SELECT [notnull] FROM pragma_table_info('SavedQuote') WHERE name = 'DeliveryDays'";
        if (Convert.ToInt64(await check.ExecuteScalarAsync()) != 0)
        {
            // SQLite changes column nullability by rebuilding the table and copying existing rows.
            await database.Database.ExecuteSqlRawAsync("""
                CREATE TABLE SavedQuote_OptionalDelivery (
                    Id INTEGER NOT NULL CONSTRAINT PK_SavedQuote PRIMARY KEY AUTOINCREMENT,
                    Supplier TEXT NOT NULL,
                    Price TEXT NOT NULL,
                    Shipping TEXT NOT NULL,
                    DeliveryDays INTEGER NULL,
                    DepositPercent TEXT NOT NULL,
                    FixedDeposit TEXT NULL,
                    SavedComparisonId INTEGER NULL,
                    CONSTRAINT FK_SavedQuote_Comparisons_SavedComparisonId
                        FOREIGN KEY (SavedComparisonId) REFERENCES Comparisons (Id)
                );
                INSERT INTO SavedQuote_OptionalDelivery
                    (Id, Supplier, Price, Shipping, DeliveryDays, DepositPercent, FixedDeposit, SavedComparisonId)
                    SELECT Id, Supplier, Price, Shipping, DeliveryDays, DepositPercent, FixedDeposit, SavedComparisonId FROM SavedQuote;
                DROP TABLE SavedQuote;
                ALTER TABLE SavedQuote_OptionalDelivery RENAME TO SavedQuote;
                CREATE INDEX IX_SavedQuote_SavedComparisonId ON SavedQuote (SavedComparisonId);
                """);
        }

        await transaction.CommitAsync();
    }
}
