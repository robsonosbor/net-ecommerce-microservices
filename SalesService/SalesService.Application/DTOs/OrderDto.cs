namespace SalesService.Application.DTOs;

public class OrderDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; }

    public OrderDto(Guid id, Guid CustomerId, DateTime createdAt, List<OrderItemDto> items)
    {
        Id = id;
        this.CustomerId = CustomerId;
        CreatedAt = createdAt;
        Items = items;
    }
}

