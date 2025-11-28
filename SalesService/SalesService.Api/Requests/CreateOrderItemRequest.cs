namespace SalesService.Api.Requests
{
    public class CreateOrderItemRequest
    {
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; } // <-- o nome no controller é Price!

        public CreateOrderItemRequest() { }

        public CreateOrderItemRequest(Guid productId, int quantity, decimal price)
        {
            ProductId = productId;
            Quantity = quantity;
            Price = price;
        }
    }
}
