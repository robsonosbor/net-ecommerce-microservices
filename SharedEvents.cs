namespace SharedEvents;

/// <summary>
/// Evento disparado quando um pedido é confirmado e o estoque precisa ser atualizado.
/// </summary>
public class OrderConfirmedEvent
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Evento disparado quando o estoque é atualizado após uma venda.
/// </summary>
public class StockUpdatedEvent
{
    public Guid ProductId { get; set; }
    public int NewQuantity { get; set; }
    public int QuantityReduced { get; set; }
    public Guid OrderId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Evento disparado quando o estoque é insuficiente para uma venda.
/// </summary>
public class InsufficientStockEvent
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int RequestedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
