using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StockService.Application.Services;
using StockService.Application.Interfaces;
using StockService.Domain.Entities;
using StockService.Domain.Exceptions;
using Xunit;

namespace StockService.Tests;

public class InMemoryProductRepository : IProductRepository
{
    private readonly List<Product> _items = new();

    public Task AddAsync(Product product)
    {
        product.Id = product.Id == Guid.Empty ? Guid.NewGuid() : product.Id;
        _items.Add(product);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _items.RemoveAll(p => p.Id == id);
        return Task.CompletedTask;
    }

    public Task<List<Product>> GetAllAsync() => Task.FromResult(_items.ToList());

    public Task<Product?> GetByIdAsync(Guid id) => Task.FromResult(_items.FirstOrDefault(p => p.Id == id));

    public Task SaveChangesAsync() => Task.CompletedTask;

    public Task UpdateAsync(Product product)
    {
        var idx = _items.FindIndex(p => p.Id == product.Id);
        if (idx >= 0) _items[idx] = product;
        return Task.CompletedTask;
    }
}

public class ProductServiceTests
{
    [Fact]
    public async Task CreateAsync_ThrowsValidation_WhenNameIsEmpty()
    {
        var repo = new InMemoryProductRepository();
        var service = new ProductService(repo, null);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(string.Empty, 5));
    }

    [Fact]
    public async Task CreateAsync_ThrowsValidation_WhenQuantityNegative()
    {
        var repo = new InMemoryProductRepository();
        var service = new ProductService(repo, null);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync("Product A", -1));
    }

    [Fact]
    public async Task CreateAsync_CreatesProduct_WhenValid()
    {
        var repo = new InMemoryProductRepository();
        var service = new ProductService(repo, null);

        var id = await service.CreateAsync("Test Product", 10);

        Assert.NotEqual(Guid.Empty, id);
        var saved = await repo.GetByIdAsync(id);
        Assert.NotNull(saved);
        Assert.Equal("Test Product", saved!.Name);
        Assert.Equal(10, saved.Quantity);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        var repo = new InMemoryProductRepository();
        var service = new ProductService(repo, null);

        var result = await service.GetByIdAsync(Guid.NewGuid());
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsDto_WhenFound()
    {
        var repo = new InMemoryProductRepository();
        var product = new Product { Id = Guid.NewGuid(), Name = "Found", Quantity = 3 };
        await repo.AddAsync(product);

        var service = new ProductService(repo, null);

        var dto = await service.GetByIdAsync(product.Id);
        Assert.NotNull(dto);
        Assert.Equal(product.Id, dto!.Id);
        Assert.Equal(product.Name, dto.Name);
        Assert.Equal(product.Quantity, dto.Quantity);
    }
}
