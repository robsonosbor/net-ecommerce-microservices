using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Moq;
using SalesService.Application.Services;
using SalesService.Domain.Entities;
using SalesService.Domain.Interfaces;
using SalesService.Application.DTOs;
using SharedEvents;
using Xunit;

namespace SalesService.Tests;

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = new();

    public Task AddAsync(Order order)
    {
        order.Id = order.Id == Guid.Empty ? Guid.NewGuid() : order.Id;
        _orders.Add(order);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _orders.RemoveAll(o => o.Id == id);
        return Task.CompletedTask;
    }

    public Task<List<Order>> GetAllAsync() => Task.FromResult(_orders.ToList());

    public Task<Order?> GetByIdAsync(Guid id) => Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));

    public Task SaveChangesAsync() => Task.CompletedTask;

    public Task UpdateAsync(Order order)
    {
        var idx = _orders.FindIndex(o => o.Id == order.Id);
        if (idx >= 0) _orders[idx] = order;
        return Task.CompletedTask;
    }
}

public class OrderServiceTests
{
    [Fact]
    public async Task GetByIdAsync_ThrowsValidation_ForEmptyGuid()
    {
        var repo = new InMemoryOrderRepository();
        var service = new OrderService(repo);

        await Assert.ThrowsAsync<SalesService.Domain.Exceptions.ValidationException>(() => service.GetByIdAsync(Guid.Empty));
    }

    [Fact]
    public async Task CreateAsync_ThrowsValidation_ForNullRequest()
    {
        var repo = new InMemoryOrderRepository();
        var service = new OrderService(repo);

        await Assert.ThrowsAsync<SalesService.Domain.Exceptions.ValidationException>(() => service.CreateAsync(null!));
    }

    [Fact]
    public async Task CreateAsync_ThrowsValidation_ForEmptyCustomerId()
    {
        var repo = new InMemoryOrderRepository();
        var dto = new CreateOrderDto { CustomerId = Guid.Empty, Items = new List<CreateOrderItemDto> { new CreateOrderItemDto { ProductId = Guid.NewGuid(), ProductName = "A", Quantity = 1, UnitPrice = 1 } } };
        var service = new OrderService(repo);

        await Assert.ThrowsAsync<SalesService.Domain.Exceptions.ValidationException>(() => service.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_CreatesOrder_WhenValid_NoStockCheck()
    {
        var repo = new InMemoryOrderRepository();
        var dto = new CreateOrderDto
        {
            CustomerId = Guid.NewGuid(),
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { ProductId = Guid.NewGuid(), ProductName = "Prod", Quantity = 2, UnitPrice = 5 }
            }
        };

        var mockPublisher = new Mock<SalesService.Application.Services.Events.IMessagePublisher>();
        mockPublisher.Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<object>())).Returns(Task.CompletedTask);

        var service = new OrderService(repo, mockPublisher.Object, null, null);

        var orderId = await service.CreateAsync(dto);

        Assert.NotEqual(Guid.Empty, orderId);
        var saved = await repo.GetByIdAsync(orderId);
        Assert.NotNull(saved);
        Assert.Equal(dto.CustomerId, saved!.CustomerId);
        Assert.Single(saved.Items);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_WhenNotFound()
    {
        var repo = new InMemoryOrderRepository();
        var service = new OrderService(repo);

        var result = await service.UpdateAsync(Guid.NewGuid(), new CreateOrderDto { CustomerId = Guid.NewGuid(), Items = new List<CreateOrderItemDto>() { new CreateOrderItemDto { ProductId = Guid.NewGuid(), ProductName = "A", Quantity = 1, UnitPrice = 1 } } });
        Assert.False(result);
    }

    [Fact]
    public async Task CreateAsync_ThrowsInsufficientStock_WhenQuantityExceedsAvailable()
    {
        var repo = new InMemoryOrderRepository();
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var dto = new CreateOrderDto
        {
            CustomerId = customerId,
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { ProductId = productId, ProductName = "Item", Quantity = 100, UnitPrice = 10 }
            }
        };

        // Mock HttpClientFactory to return insufficient stock (only 10 available)
        var mockHttpFactory = new Mock<IHttpClientFactory>();
        var mockHandler = new MockHttpMessageHandler(productId, 10);
        var httpClient = new HttpClient(mockHandler);
        mockHttpFactory.Setup(f => f.CreateClient("stock")).Returns(httpClient);

        var mockPublisher = new Mock<SalesService.Application.Services.Events.IMessagePublisher>();
        var service = new OrderService(repo, mockPublisher.Object, mockHttpFactory.Object, null);

        // Should throw InsufficientStockException
        await Assert.ThrowsAsync<SalesService.Domain.Exceptions.InsufficientStockException>(() => service.CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_SucceedsWithStockValidation_WhenQuantityAvailable()
    {
        var repo = new InMemoryOrderRepository();
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var dto = new CreateOrderDto
        {
            CustomerId = customerId,
            Items = new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto { ProductId = productId, ProductName = "Item", Quantity = 5, UnitPrice = 10 }
            }
        };

        // Mock HttpClientFactory to return sufficient stock (20 available)
        var mockHttpFactory = new Mock<IHttpClientFactory>();
        var mockHandler = new MockHttpMessageHandler(productId, 20);
        var httpClient = new HttpClient(mockHandler);
        mockHttpFactory.Setup(f => f.CreateClient("stock")).Returns(httpClient);

        var mockPublisher = new Mock<SalesService.Application.Services.Events.IMessagePublisher>();
        mockPublisher.Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<object>())).Returns(Task.CompletedTask);
        var service = new OrderService(repo, mockPublisher.Object, mockHttpFactory.Object, null);

        var orderId = await service.CreateAsync(dto);

        Assert.NotEqual(Guid.Empty, orderId);
        var saved = await repo.GetByIdAsync(orderId);
        Assert.NotNull(saved);
        Assert.Equal(customerId, saved!.CustomerId);
    }
}

/// <summary>
/// Mock HttpMessageHandler for testing stock API responses
/// </summary>
public class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly Guid _productId;
    private readonly int _quantity;

    public MockHttpMessageHandler(Guid productId, int quantity)
    {
        _productId = productId;
        _quantity = quantity;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri?.ToString().Contains($"api/products/{_productId}") ?? false)
        {
            var product = new { Id = _productId, Name = "TestProduct", Quantity = _quantity };
            var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(product), System.Text.Encoding.UTF8, "application/json");
            return Task.FromResult(new HttpResponseMessage { StatusCode = System.Net.HttpStatusCode.OK, Content = content });
        }

        return Task.FromResult(new HttpResponseMessage { StatusCode = System.Net.HttpStatusCode.NotFound });
    }
}
