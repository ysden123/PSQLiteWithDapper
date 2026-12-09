using Dapper;
using Microsoft.Data.Sqlite;
using PSQLiteWithDapper.Data;
using Serilog;

namespace PSQLiteWithDapper.Service
{
    internal class ProductService : IProductService
    {
        private readonly ILogger log;

        private SqliteConnection Connection { get; init; } = ConnectionService.Instance.Connection;

        public ProductService(ILogger logger)
        {
            log = logger.ForContext<ProductService>();

            try
            {
                using var command = Connection.CreateCommand();
                command.CommandText = """
                CREATE TABLE IF NOT EXISTS products (
                    id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    name TEXT NOT NULL
                    );  
                """;
                command.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                log.Error(ex, "Error creating products table");
                throw;
            }
        }

        async Task IProductService.DeleteAsync(Product product)
        {
            using var command = Connection.CreateCommand();
            command.CommandText ="DELETE FROM products WHERE Id = @Id";
            await Connection.ExecuteAsync(command.CommandText, new { product.Id });
        }

        async Task<Product?> IProductService.GetProductByIdAsync(int id)
        {
            using var command = Connection.CreateCommand();
            command.CommandText = """
                SELECT Id, Name, Price FROM products WHERE Id = @Id
                """;
            var result = await Connection.QueryAsync<Product>(command.CommandText, new { Id = id });
            return result.FirstOrDefault();
        }

        async Task IProductService.InsertAsync(Product product)
        {
            // Id в SQL не передаем — SQLite сгенерирует его автоматически и вернет через RETURNING
            const string sql = """
                    INSERT INTO products (Name)
                    VALUES (@Name)
                    RETURNING Id;
                    """;

            int newId = await Connection.ExecuteScalarAsync<int>(sql, product);
            product?.Id = newId; // сразу записываем сгенерированный Id в объект
        }

        async Task<IEnumerable<Product>> IProductService.ListProductsAsync()
        {
            try
            {
                const string sql = """
                    SELECT Id, Name
                    FROM products
                    ORDER BY Name;
                    """;

                // QueryAsync автоматически мапит каждую строку в экземпляр Product
                IEnumerable<Product> items = await Connection.QueryAsync<Product>(sql);

                return items.AsList();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error while fetching products from database");
                throw;
            }
        }

        async Task IProductService.UpdateAsync(Product product)
        {
            try
            {
                const string sql = """
                    UPDATE products
                    SET Name = @Name
                    WHERE Id = @Id;
                    """;
                //var result =await Connection.ExecuteScalarAsync<int>(sql, product);
                var result =await Connection.ExecuteAsync(sql, product);
                if (result == 0)
                {
                    log.Warning("No product found with Id {ProductId} to update", product.Id);
                }
            }
            catch (Exception ex)
            {
                log.Error(ex, "Error updating product with Id {ProductId}", product.Id);
                throw;
            }
        }
    }
}
