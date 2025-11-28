using Microsoft.EntityFrameworkCore;
using StockService.Application.Interfaces;
using StockService.Domain.Entities;
using StockService.Infrastructure.Data;

namespace StockService.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly StockDbContext _db;

    public ProductRepository(StockDbContext db) => _db = db;

    public Task<Product?> GetByIdAsync(Guid id) =>
        _db.Products.FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Product>> GetAllAsync() =>
        _db.Products.ToListAsync();

    public Task AddAsync(Product product)
    {
        _db.Products.Add(product);
        return Task.CompletedTask;
    }

    public async Task UpdateAsync(Product product)
    {
        var existing = await _db.Products.FirstOrDefaultAsync(p => p.Id == product.Id);
        if (existing == null) return;
        existing.Name = product.Name;
        existing.Quantity = product.Quantity;
    }

    public async Task DeleteAsync(Guid id)
    {
        var existing = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (existing == null) return;
        _db.Products.Remove(existing);
    }

    public Task SaveChangesAsync() =>
        _db.SaveChangesAsync();
}
