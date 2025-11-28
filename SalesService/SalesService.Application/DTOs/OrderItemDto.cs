namespace SalesService.Application.DTOs;

public class OrderItemDto
{
    public Guid Id { get; set; }
    public string ProductName { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }

    public OrderItemDto(Guid id, string productName, int quantity, decimal price)
    {
        Id = id;
        ProductName = productName;
        Quantity = quantity;
        Price = price;
    }
}
