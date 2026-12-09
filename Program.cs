using Dapper;
using Microsoft.Data.Sqlite;
using PSQLiteWithDapper.Data;
using PSQLiteWithDapper.Service;
using Serilog;

namespace PSQLiteWithDapper
{
    internal class Program
    {
        static async Task Main()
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

            ConnectionService.Initialize($"Data Source={dbFilePath}", Log.Logger);

            IProductService? productService = new ProductService(Log.Logger);

            Log.Information("");
            Log.Information("Adding products...");
            await AddProducts(productService!);
            await ShowAllProducts(productService!);

            Log.Information("");
            Log.Information("Editing products...");
            await EditProduct(productService!);
            await ShowAllProducts(productService!);

            Log.Information("");
            Log.Information("Deleting products...");
            await DeleteProduct(productService!);
            await ShowAllProducts(productService!);

            try
            {
                ConnectionService.Instance.CloseConnection();

                if (File.Exists(dbFilePath))
                    File.Delete(dbFilePath);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "An error occurred during execution.");
            }
            finally
            {
                Log.Information("Finished");
                Log.CloseAndFlush();
            }
        }

        private static async Task AddProducts(IProductService productService)
        {
            if (productService == null)
            {
                Log.Error("Product service is not initialized.");
                return;
            }
            var newProduct = new Product { Name = "Product 1" };
            await productService.InsertAsync(newProduct);
            Log.Information("Inserted product: {newProduct}", newProduct);
            newProduct = new Product { Name = "Product 3" };
            await productService.InsertAsync(newProduct);
            Log.Information("Inserted product: {newProduct}", newProduct);
            newProduct = new Product { Name = "Product 2" };
            await productService.InsertAsync(newProduct);
            Log.Information("Inserted product: {newProduct}", newProduct);
        }

        private static async Task EditProduct(IProductService productService)
        {
            if (productService == null)
            {
                Log.Error("Product service is not initialized.");
                return;
            }
            var products = await productService.ListProductsAsync();
            if (products != null && products.Count<Product>() > 1)
            {
                var originalProduct = products.ElementAt(1);
                originalProduct.Name = "Updated Product Name";
                await productService.UpdateAsync(originalProduct);
                Log.Information("Updated product: {product}", originalProduct);
            }
            else
            {
                Log.Warning("No products available to edit.");
            }
        }

        private static async Task DeleteProduct(IProductService productService)
        {
            if (productService == null)
            {
                Log.Error("Product service is not initialized.");
                return;
            }
            var products = await productService.ListProductsAsync();
            if (products != null && products.Count<Product>() > 1)
            {
                var productToDelete = products.ElementAt(1);
                await productService.DeleteAsync(productToDelete);
                Log.Information("Deleted product: {product}", productToDelete);
            }
            else
            {
                Log.Warning("No products available to delete.");
            }
        }

        private static async Task<List<Product>> GetAvailableProducts(IProductService productService)
        {
            if (productService == null)
            {
                Log.Error("Product service is not initialized.");
                return [];
            }
            var products = await productService.ListProductsAsync();
            foreach (var product in products)
            {
                Log.Information("Product: {Id} - {Name}", product.Id, product.Name);
            }
            return products?.ToList() ?? [];
        }

        private static async Task ShowAllProducts(IProductService productService)
        {
            if (productService == null)
            {
                Log.Error("Product service is not initialized.");
                return;
            }
            var products = await productService.ListProductsAsync();
            foreach (var product in products)
            {
                Log.Information("Product: {Id} - {Name}", product.Id, product.Name);
            }
        }
    }
}
