using Dapper;
using Microsoft.Data.Sqlite;
using Serilog;

namespace PSQLiteWithDapper
{
    public record Product
    {
        public Int64 Id { get; set; }
        public string? Name { get; set; }
    }

    internal class Program
    {
        static async Task Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
              .MinimumLevel.Debug()
              .Enrich.WithThreadId()
              .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} [{ThreadId}] {Message:lj}{NewLine}{Exception}")
              .WriteTo.File("logs/PDBSQLite.log",
              rollingInterval: RollingInterval.Day,
              outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} [{ThreadId}] {Message:lj}{NewLine}{Exception}")
          .CreateLogger();

            Log.Information("");
            Log.Information("Started");

            Directory.CreateDirectory("db");
            var dbFilePath = Path.Combine("db", "testDB.db");

            if (File.Exists(dbFilePath))
                File.Delete(dbFilePath);

            try
            {
                string connectionString = $"Data Source={dbFilePath}";
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    using var command = connection.CreateCommand();
                    command.CommandText =
                       @"
                            CREATE TABLE products (
                                id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                                name TEXT NOT NULL
                            );
                        ";
                    command.ExecuteNonQuery();
                }

                var newProduct = new Product { Name = "Product 1" };
                await InsertAsync(connectionString, newProduct);
                Log.Information("Inserted product: {newProduct}", newProduct);

                newProduct = new Product { Name = "Product 3" };
                await InsertAsync(connectionString, newProduct);
                Log.Information("Inserted product: {newProduct}", newProduct);

                newProduct = new Product { Name = "Product 2" };
                await InsertAsync(connectionString, newProduct);
                Log.Information("Inserted product: {newProduct}", newProduct);

                var result = await GetAvailableProductsAsync(connectionString);
                if (result != null)
                {
                    foreach (var product in result)
                    {
                        Log.Information("Product: {Id} - {Name}", product.Id, product.Name);
                    }
                }

                // Clean up
                SqliteConnection.ClearAllPools();
            }
            catch (Exception ex)
            {
                Log.Error(ex, ex.Message);
            }

            if (File.Exists(dbFilePath))
                File.Delete(dbFilePath);
        }

        public static async Task InsertAsync(string connectionString, Product product)
        {
            await using var connection = new SqliteConnection(connectionString);
            await connection.OpenAsync();

            // Id в SQL не передаем — SQLite сгенерирует его автоматически и вернет через RETURNING
            const string sql = """
            INSERT INTO Products (Name)
            VALUES (@Name)
            RETURNING Id;
            """;

            int newId = await connection.ExecuteScalarAsync<int>(sql, product);
            product?.Id = newId; // сразу записываем сгенерированный Id в объект

            return;
        }

        private static async Task<List<Product>> GetAvailableProductsAsync(string connectionString)
        {
            try
            {
                await using var connection = new SqliteConnection(connectionString);
                await connection.OpenAsync();

                const string sql = """
            SELECT Id, Name
            FROM Products
            ORDER BY Name;
            """;

                // QueryAsync автоматически мапит каждую строку в экземпляр Product
                IEnumerable<Product> items = await connection.QueryAsync<Product>(
                    sql
                );

                await connection.CloseAsync();
                connection.Dispose();

                return items.AsList();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error while fetching products from database");
                throw;
            }
        }
    }
}
