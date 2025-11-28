namespace SalesService.Application.DTOs;

public class CreateOrderDto
{
    public Guid CustomerId { get; set; } = Guid.Empty;
    public List<CreateOrderItemDto> Items { get; set; } = new();

    public Guid OrderId { get; set;} = Guid.Empty;
    public CreateOrderDto(Guid customerId, List<CreateOrderItemDto> items)
    {
        CustomerId = customerId;
        Items = items;
    }
}
