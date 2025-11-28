using StockService.Application.DTOs;
using StockService.Application.Interfaces;
using StockService.Domain.Entities;
using StockService.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using DomainAppEx = StockService.Domain.Exceptions.ApplicationException;

namespace StockService.Application.Services;

public class ProductService
{
    private readonly IProductRepository _repo;
    private readonly ILogger<ProductService> _logger;

    public ProductService(IProductRepository repo, ILogger<ProductService>? logger = null)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _logger = logger;
    }

    public async Task<List<ProductDto>> GetAllAsync()
    {
        try
        {
            _logger?.LogInformation("Iniciando busca de todos os produtos");
            var items = await _repo.GetAllAsync();

            _logger?.LogInformation(
                "Produtos recuperados com sucesso. Total: {ProductCount}, " +
                "Quantidade em estoque: {TotalQuantity}",
                items.Count,
                items.Sum(p => p.Quantity));

            return items.Select(x => new ProductDto(x.Id, x.Name, x.Quantity)).ToList();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao buscar todos os produtos");
            throw new InternalServerException("GetAllAsync", ex);
        }
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do produto não pode ser vazio");

            _logger?.LogInformation("Buscando produto por ID. ProductId: {ProductId}", id);
            var p = await _repo.GetByIdAsync(id);
            if (p == null)
            {
                _logger?.LogWarning("Produto não encontrado. ProductId: {ProductId}", id);
                return null;
            }

            _logger?.LogInformation(
                "Produto recuperado com sucesso. ProductId: {ProductId}, " +
                "Nome: {ProductName}, Quantidade: {Quantity}",
                id,
                p.Name,
                p.Quantity);

            return new ProductDto(p.Id, p.Name, p.Quantity);
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao buscar produto por ID. ProductId: {ProductId}", id);
            throw new InternalServerException("GetByIdAsync", ex);
        }
    }

    public async Task<Guid> CreateAsync(string name, int quantity)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ValidationException("name", "Nome do produto não pode ser vazio");

            if (quantity < 0)
                throw new ValidationException("quantity", "Quantidade não pode ser negativa");

            _logger?.LogInformation(
                "Criando novo produto. Nome: {ProductName}, Quantidade inicial: {Quantity}",
                name.Trim(),
                quantity);

            var product = new Product { Name = name.Trim(), Quantity = quantity };
            await _repo.AddAsync(product);
            await _repo.SaveChangesAsync();

            _logger?.LogInformation(
                "Produto criado e persistido com sucesso. ProductId: {ProductId}, " +
                "Nome: {ProductName}, Quantidade: {Quantity}",
                product.Id,
                product.Name,
                product.Quantity);
            return product.Id;
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Erro ao criar produto {ProductName}", name);
            throw new InternalServerException("CreateAsync", ex);
        }
    }

    public async Task<bool> UpdateAsync(Guid id, string name, int quantity)
    {
        try
        {
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do produto não pode ser vazio");

            if (string.IsNullOrWhiteSpace(name))
                throw new ValidationException("name", "Nome do produto não pode ser vazio");

            if (quantity < 0)
                throw new ValidationException("quantity", "Quantidade não pode ser negativa");

            _logger?.LogInformation(
                "Iniciando atualização de produto. ProductId: {ProductId}, " +
                "Novo nome: {ProductName}, Nova quantidade: {Quantity}",
                id,
                name.Trim(),
                quantity);

            var existing = await _repo.GetByIdAsync(id);
            if (existing == null)
            {
                _logger?.LogWarning(
                    "Produto não encontrado para atualizar. ProductId: {ProductId}",
                    id);
                return false;
            }

            var oldName = existing.Name;
            var oldQuantity = existing.Quantity;

            existing.Name = name.Trim();
            existing.Quantity = quantity;

            await _repo.UpdateAsync(existing);
            await _repo.SaveChangesAsync();

            _logger?.LogInformation(
                "Produto atualizado com sucesso. ProductId: {ProductId}, " +
                "NomeAnterior: {OldName}, NovoNome: {NewName}, " +
                "QuantidadeAnterior: {OldQuantity}, NovaQuantidade: {NewQuantity}",
                id,
                oldName,
                name.Trim(),
                oldQuantity,
                quantity);

            return true;
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Erro ao atualizar produto. ProductId: {ProductId}",
                id);
            throw new InternalServerException("UpdateAsync", ex);
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        try
        {
            if (id == Guid.Empty)
                throw new ValidationException("id", "ID do produto não pode ser vazio");

            _logger?.LogInformation(
                "Iniciando deleção de produto. ProductId: {ProductId}",
                id);

            var existing = await _repo.GetByIdAsync(id);
            if (existing == null)
            {
                _logger?.LogWarning(
                    "Produto não encontrado para deletar. ProductId: {ProductId}",
                    id);
                return false;
            }

            var productName = existing.Name;
            var productQuantity = existing.Quantity;

            await _repo.DeleteAsync(id);
            await _repo.SaveChangesAsync();

            _logger?.LogInformation(
                "Produto deletado com sucesso. ProductId: {ProductId}, " +
                "Nome: {ProductName}, Quantidade: {Quantity}",
                id,
                productName,
                productQuantity);

            return true;
        }
        catch (DomainAppEx)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                ex,
                "Erro ao deletar produto. ProductId: {ProductId}",
                id);
            throw new InternalServerException("DeleteAsync", ex);
        }
    }
}

