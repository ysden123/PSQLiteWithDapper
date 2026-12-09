using PSQLiteWithDapper.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSQLiteWithDapper.Service
{
    public interface IProductService
    {
        public Task InsertAsync(Product product);
        public Task UpdateAsync(Product product);
        public Task DeleteAsync(Product product);
        public Task<Product?> GetProductByIdAsync(int id);
        public Task<IEnumerable<Product>> ListProductsAsync();
    }
}
