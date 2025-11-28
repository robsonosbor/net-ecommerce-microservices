using SalesService.Application.DTOs;

public class CreateOrderRequest
{
    public Guid CustomerId { get; set; } = Guid.Empty;
    public List<CreateOrderItemDto> Items { get; set; } = new();
}
