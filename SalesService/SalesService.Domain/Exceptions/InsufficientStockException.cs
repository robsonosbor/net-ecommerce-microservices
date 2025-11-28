namespace SalesService.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando não há estoque suficiente para uma operação.
/// Retorna HTTP 400.
/// </summary>
public class InsufficientStockException : ApplicationException
{
    public Guid ProductId { get; set; }
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }

    public InsufficientStockException(Guid productId, int requestedQuantity, int availableQuantity)
        : base(
            message: $"Estoque insuficiente para o produto '{productId}'. Solicitado: {requestedQuantity}, Disponível: {availableQuantity}.",
            errorCode: "INSUFFICIENT_STOCK",
            httpStatusCode: 400
        )
    {
        ProductId = productId;
        RequestedQuantity = requestedQuantity;
        AvailableQuantity = availableQuantity;
    }
}
