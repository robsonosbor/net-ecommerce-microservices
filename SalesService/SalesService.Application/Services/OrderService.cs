using SalesService.Domain.Interfaces;
using SalesService.Domain.Entities;
using SalesService.Application.DTOs;
using System.Net.Http.Json;
using SharedEvents;
using SalesService.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using DomainAppEx = SalesService.Domain.Exceptions.ApplicationException;

namespace SalesService.Application.Services;

public class OrderService
{
    private readonly IOrderRepository _repo;
    private readonly Services.Events.IMessagePublisher? _publisher;
    private readonly IHttpClientFactory? _httpFactory;
    private readonly ILogger<OrderService>? _logger;

    public OrderService(
        IOrderRepository repo, 
        Services.Events.IMessagePublisher? publisher = null, 
        IHttpClientFactory? httpFactory = null,
        ILogger<OrderService>? logger = null)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _publisher = publisher;
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public async Task<List<OrderDto>> GetAllAsync()
    {
        try
        {
            _logger?.LogInformation("Buscando todos os pedidos");
            var orders = await _repo.GetAllAsync();

            return orders.Select(o => new OrderDto(
                o.Id,
                o.CustomerId,
                o.CreatedAt,
                o.Items.Select(i => new OrderItemDto(
                    i.Id,
                    i.ProductName,
                    i.Quantity,
                    i.Price
                )).ToList()
            )).ToList();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao buscar todos os pedidos");
            throw new InternalServerException("GetAllAsync", ex);
        }
    }

    public async Task<OrderDto?> GetByIdAsync(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do pedido não pode ser vazio");

            _logger?.LogInformation("Buscando pedido {OrderId}", id);
            var order = await _repo.GetByIdAsync(id);
            if (order == null)
            {
                _logger?.LogWarning("Pedido {OrderId} não encontrado", id);
                throw new NotFoundException("Pedido", id);
            }

            return new OrderDto(
                order.Id,
                order.CustomerId,
                order.CreatedAt,
                order.Items.Select(i => new OrderItemDto(
                    i.Id,
                    i.ProductName,
                    i.Quantity,
                    i.Price
                )).ToList()
            );
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao buscar pedido {OrderId}", id);
            throw new InternalServerException("GetByIdAsync", ex);
        }
    }

    public async Task<Guid> CreateAsync(CreateOrderDto request)
    {
        try
        {
            if (request == null)
                throw new ValidationException("request", "Dados do pedido não podem ser nulos");

            if (request.CustomerId == Guid.Empty)
                throw new ValidationException("CustomerId", "ID do cliente não pode ser vazio");

            if (request.Items == null || !request.Items.Any())
                throw new ValidationException("Items", "Pedido deve conter pelo menos um item");

            _logger?.LogInformation("Criando novo pedido para cliente {CustomerId}", request.CustomerId);

            // Validação de estoque (se um HttpClient "stock" estiver registrado)
            if (_httpFactory != null)
            {
                var client = _httpFactory.CreateClient("stock");
                foreach (var it in request.Items)
                {
                    try
                    {
                        var prod = await client.GetFromJsonAsync<ProductInfo>($"api/products/{it.ProductId}");
                        if (prod == null)
                        {
                            _logger?.LogWarning("Produto {ProductId} não encontrado no StockService", it.ProductId);
                            throw new NotFoundException($"Produto '{it.ProductId}' não encontrado no StockService");
                        }

                        if (prod.Quantity < it.Quantity)
                        {
                            _logger?.LogWarning(
                                "Estoque insuficiente para o produto {ProductId}. Disponível: {Available}, Requisitado: {Requested}",
                                it.ProductId, prod.Quantity, it.Quantity);
                            throw new InsufficientStockException(it.ProductId, it.Quantity, prod.Quantity);
                        }

                        _logger?.LogInformation("Validação de estoque passou para produto {ProductId}", it.ProductId);
                    }
                    catch (ValidationException)
                    {
                        throw;
                    }
                    catch (NotFoundException)
                    {
                        throw;
                    }
                    catch (InsufficientStockException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Erro ao validar estoque do produto {ProductId}", it.ProductId);
                        throw new InternalServerException($"Validar estoque do produto {it.ProductId}", ex);
                    }
                }
            }

            var order = new Order
            {
                Id = Guid.NewGuid(),
                CustomerId = request.CustomerId,
                CreatedAt = DateTime.UtcNow,
                Items = request.Items.Select(i => new OrderItem
                {
                    Id = Guid.NewGuid(),
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Price = i.UnitPrice,
                    Quantity = i.Quantity
                }).ToList()
            };

            await _repo.AddAsync(order);
            await _repo.SaveChangesAsync();
            _logger?.LogInformation("Pedido {OrderId} salvo com sucesso", order.Id);

            // Publicar evento de pedido confirmado por item
            if (_publisher != null)
            {
                try
                {
                    var tasks = order.Items.Select(item =>
                    {
                        var evt = new OrderConfirmedEvent
                        {
                            OrderId = order.Id,
                            ProductId = item.ProductId,
                            Quantity = item.Quantity,
                            CreatedAt = DateTime.UtcNow
                        };

                        _logger?.LogInformation("Publicando evento OrderConfirmed para produto {ProductId}", item.ProductId);
                        return _publisher.PublishAsync("orders.exchange", string.Empty, evt);
                    });

                    await Task.WhenAll(tasks);
                    _logger?.LogInformation("Eventos publicados com sucesso para pedido {OrderId}", order.Id);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Erro ao publicar eventos para pedido {OrderId}", order.Id);
                    // Não propagar - o pedido foi criado, apenas falhou a notificação
                }
            }

            return order.Id;
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao criar pedido");
            throw new InternalServerException("CreateAsync", ex);
        }
    }

    public async Task<bool> UpdateAsync(Guid id, CreateOrderDto request)
    {
        try
        {
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do pedido não pode ser vazio");

            if (request == null)
                throw new ValidationException("request", "Dados do pedido não podem ser nulos");

            _logger?.LogInformation("Atualizando pedido {OrderId}", id);

            var existing = await _repo.GetByIdAsync(id);
            if (existing == null)
            {
                _logger?.LogWarning("Pedido {OrderId} não encontrado para atualizar", id);
                return false;
            }

            existing.CustomerId = request.CustomerId;
            existing.Items.Clear();
            existing.Items = request.Items.Select(i => new OrderItem
            {
                Id = Guid.NewGuid(),
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Price = i.UnitPrice,
                Quantity = i.Quantity
            }).ToList();

            await _repo.UpdateAsync(existing);
            await _repo.SaveChangesAsync();
            _logger?.LogInformation("Pedido {OrderId} atualizado com sucesso", id);
            return true;
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao atualizar pedido {OrderId}", id);
            throw new InternalServerException("UpdateAsync", ex);
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do pedido não pode ser vazio");

            _logger?.LogInformation("Deletando pedido {OrderId}", id);

            var existing = await _repo.GetByIdAsync(id);
            if (existing == null)
            {
                _logger?.LogWarning("Pedido {OrderId} não encontrado para deletar", id);
                return false;
            }

            await _repo.DeleteAsync(id);
            await _repo.SaveChangesAsync();
            _logger?.LogInformation("Pedido {OrderId} deletado com sucesso", id);
            return true;
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao deletar pedido {OrderId}", id);
            throw new InternalServerException("DeleteAsync", ex);
        }
    }

    private class ProductInfo
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }
}

