using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SalesService.Application.Services;
using SalesService.Application.DTOs;
using SalesService.Domain.Exceptions;
using DomainAppEx = SalesService.Domain.Exceptions.ApplicationException;

namespace SalesService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrderController : ControllerBase
{
    private readonly OrderService _service;
    private readonly ILogger<OrderController> _logger;

    public OrderController(OrderService service, ILogger<OrderController> logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetAll()
    {
        try
        {
            _logger.LogInformation("Endpoint GetAll chamado. Buscando todos os pedidos");
            var items = await _service.GetAllAsync();

            _logger.LogInformation(
                "Endpoint GetAll retornando com sucesso. Total de pedidos: {OrderCount}",
                items.Count);

            return Ok(items);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint GetAll ao buscar pedidos");
            throw new InternalServerException("Buscar todos os pedidos", ex);
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderDto>> GetById(Guid id)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint GetById chamado. OrderId: {OrderId}",
                id);
            
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do pedido não pode ser vazio");

            var order = await _service.GetByIdAsync(id);
            if (order == null)
            {
                _logger.LogWarning(
                    "Pedido não encontrado no endpoint GetById. OrderId: {OrderId}",
                    id);
                throw new NotFoundException("Pedido", id);
            }

            _logger.LogInformation(
                "Endpoint GetById retornando com sucesso. OrderId: {OrderId}",
                id);

            return Ok(order);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint GetById. OrderId: {OrderId}", id);
            throw new InternalServerException("Buscar pedido por ID", ex);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto request)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint Create chamado. CustomerId: {CustomerId}, Itens: {ItemCount}",
                request?.CustomerId,
                request?.Items?.Count ?? 0);

            if (!ModelState.IsValid)
                throw new ValidationException(
                    new Dictionary<string, string> { { "request", "Dados de entrada inválidos" } }
                );

            if (request?.CustomerId == Guid.Empty)
                throw new ValidationException("CustomerId", "ID do cliente não pode ser vazio");

            if (request?.Items == null || !request.Items.Any())
                throw new ValidationException("Items", "Pedido deve conter pelo menos um item");

            var dtoItems = request.Items
                .Select(x => new SalesService.Application.DTOs.CreateOrderItemDto(
                    x.ProductId,
                    x.Quantity,
                    x.UnitPrice
                )).ToList();

            var dtoOrder = new SalesService.Application.DTOs.CreateOrderDto(
                request.CustomerId,
                dtoItems
            );

            var orderId = await _service.CreateAsync(dtoOrder);

            _logger.LogInformation(
                "Endpoint Create retornando com sucesso. OrderId: {OrderId}, CustomerId: {CustomerId}",
                orderId,
                request.CustomerId);

            return CreatedAtAction(nameof(GetById), new { id = orderId }, null);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint Create ao criar pedido");
            throw new InternalServerException("Criar pedido", ex);
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateOrderDto request)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint Update chamado. OrderId: {OrderId}, Itens: {ItemCount}",
                id,
                request?.Items?.Count ?? 0);

            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do pedido não pode ser vazio");

            if (!ModelState.IsValid)
                throw new ValidationException(
                    new Dictionary<string, string> { { "request", "Dados de entrada inválidos" } }
                );

            var ok = await _service.UpdateAsync(id, request);
            if (!ok)
            {
                _logger.LogWarning(
                    "Pedido não encontrado para atualizar no endpoint Update. OrderId: {OrderId}",
                    id);
                throw new NotFoundException("Pedido", id);
            }

            _logger.LogInformation(
                "Endpoint Update retornando com sucesso. OrderId: {OrderId}",
                id);

            return NoContent();
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint Update. OrderId: {OrderId}", id);
            throw new InternalServerException("Atualizar pedido", ex);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint Delete chamado. OrderId: {OrderId}",
                id);

            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do pedido não pode ser vazio");

            var ok = await _service.DeleteAsync(id);
            if (!ok)
            {
                _logger.LogWarning(
                    "Pedido não encontrado para deletar no endpoint Delete. OrderId: {OrderId}",
                    id);
                throw new NotFoundException("Pedido", id);
            }

            _logger.LogInformation(
                "Endpoint Delete retornando com sucesso. OrderId: {OrderId}",
                id);

            return NoContent();
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint Delete. OrderId: {OrderId}", id);
            throw new InternalServerException("Deletar pedido", ex);
        }
    }
}

