using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using StockService.Application.Services;
using StockService.Domain.Exceptions;
using DomainAppEx = StockService.Domain.Exceptions.ApplicationException;

namespace StockService.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly ProductService _service;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(ProductService service, ILogger<ProductsController> logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            _logger.LogInformation("Endpoint GetAll chamado. Buscando todos os produtos");
            var result = await _service.GetAllAsync();

            _logger.LogInformation(
                "Endpoint GetAll retornando com sucesso. Total de produtos: {ProductCount}",
                result.Count);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint GetAll ao buscar todos os produtos");
            throw new InternalServerException("Buscar todos os produtos", ex);
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint GetById chamado. ProductId: {ProductId}",
                id);

            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do produto não pode ser vazio");

            var result = await _service.GetByIdAsync(id);
            if (result is null)
            {
                _logger.LogWarning(
                    "Produto não encontrado no endpoint GetById. ProductId: {ProductId}",
                    id);
                throw new NotFoundException("Produto", id);
            }

            _logger.LogInformation(
                "Endpoint GetById retornando com sucesso. ProductId: {ProductId}",
                id);

            return Ok(result);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint GetById. ProductId: {ProductId}", id);
            throw new InternalServerException("Buscar produto por ID", ex);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint Create chamado. Nome: {ProductName}, Quantidade: {Quantity}",
                request?.Name,
                request?.Quantity);

            if (!ModelState.IsValid)
                throw new ValidationException(
                    new Dictionary<string, string> { { "request", "Dados de entrada inválidos" } }
                );

            if (request == null)
                throw new ValidationException("request", "Dados do produto não podem ser nulos");

            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ValidationException("Name", "Nome do produto não pode ser vazio");

            if (request.Quantity < 0)
                throw new ValidationException("Quantity", "Quantidade não pode ser negativa");

            var id = await _service.CreateAsync(request.Name, request.Quantity);

            _logger.LogInformation(
                "Endpoint Create retornando com sucesso. ProductId: {ProductId}, Nome: {ProductName}",
                id,
                request.Name);

            return CreatedAtAction(nameof(GetById), new { id }, null);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint Create ao criar produto");
            throw new InternalServerException("Criar produto", ex);
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint Update chamado. ProductId: {ProductId}, Novo nome: {ProductName}, Nova quantidade: {Quantity}",
                id,
                request?.Name,
                request?.Quantity);

            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do produto não pode ser vazio");

            if (!ModelState.IsValid)
                throw new ValidationException(
                    new Dictionary<string, string> { { "request", "Dados de entrada inválidos" } }
                );

            if (request == null)
                throw new ValidationException("request", "Dados do produto não podem ser nulos");

            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ValidationException("Name", "Nome do produto não pode ser vazio");

            if (request.Quantity < 0)
                throw new ValidationException("Quantity", "Quantidade não pode ser negativa");

            var ok = await _service.UpdateAsync(id, request.Name, request.Quantity);
            if (!ok)
            {
                _logger.LogWarning(
                    "Produto não encontrado para atualizar no endpoint Update. ProductId: {ProductId}",
                    id);
                throw new NotFoundException("Produto", id);
            }

            _logger.LogInformation(
                "Endpoint Update retornando com sucesso. ProductId: {ProductId}",
                id);

            return NoContent();
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no endpoint Update. ProductId: {ProductId}", id);
            throw new InternalServerException("Atualizar produto", ex);
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            _logger.LogInformation(
                "Endpoint Delete chamado. ProductId: {ProductId}",
                id);

            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do produto não pode ser vazio");

            var ok = await _service.DeleteAsync(id);
            if (!ok)
            {
                _logger.LogWarning(
                    "Produto não encontrado para deletar no endpoint Delete. ProductId: {ProductId}",
                    id);
                throw new NotFoundException("Produto", id);
            }

            _logger.LogInformation(
                "Endpoint Delete retornando com sucesso. ProductId: {ProductId}",
                id);

            return NoContent();
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao deletar produto {ProductId}", id);
            throw new InternalServerException("Deletar produto", ex);
        }
    }
}

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class UpdateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
