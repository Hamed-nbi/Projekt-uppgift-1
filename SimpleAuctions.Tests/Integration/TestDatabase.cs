using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace SimpleAuctions.Tests.Integration;

public static class TestDatabase
{
    // Läser connection stringen från miljövariabeln (steg 3).
    public static string ConnectionString
    {
        get
        {
            string cs = Environment.GetEnvironmentVariable("ConnectionStrings__AuctionDatabase")
                ?? throw new InvalidOperationException(
                    "Sätt miljövariabeln ConnectionStrings__AuctionDatabase till testdatabasen.");

            // Skydd: töm aldrig en databas som inte är en testdatabas.
            if (!new MySqlConnectionStringBuilder(cs).Database.EndsWith("_tests", StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Databastesterna får bara köras mot en databas vars namn slutar på _tests.");

            return cs;
        }
    }

    // För tester som skapar ett repository: new BidRepository(TestDatabase.Configuration)
    public static IConfiguration Configuration => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AuctionDatabase"] = ConnectionString
        })
        .Build();

    // Tar bort alla tabeller, skapar dem igen från schema.sql och laddar seed-test.sql.
    public static async Task ResetAsync()
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();

        var tables = new List<string>();
        await using (var list = new MySqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE();",
            connection))
        {
            await using var reader = await list.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                tables.Add(reader.GetString(0));
        }

        if (tables.Count > 0)
        {
            string tableList = string.Join(", ", tables.Select(t => $"`{t}`"));
            await Execute(connection,
                $"SET FOREIGN_KEY_CHECKS = 0; DROP TABLE {tableList}; SET FOREIGN_KEY_CHECKS = 1;");
        }

        await Execute(connection, await ReadScript("schema.sql"));
        await Execute(connection, await ReadScript("seed-test.sql"));
    }

    // Gör en registrerad användare till administratör (används av admin-testerna).
    public static async Task MakeAdminAsync(string email)
    {
        await using var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "UPDATE users SET is_admin = 1 WHERE email = @email;", connection);
        command.Parameters.AddWithValue("@email", email);
        await command.ExecuteNonQueryAsync();
    }

    private static Task<string> ReadScript(string name) =>
        File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Database", name));

    private static async Task Execute(MySqlConnection connection, string sql)
    {
        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

// Databastester körs en i taget så att de inte skriver över varandras data.
[CollectionDefinition("Database", DisableParallelization = true)]
public class DatabaseCollection { }