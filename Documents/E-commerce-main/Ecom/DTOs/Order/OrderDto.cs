using Ecom.DTOs.Address;

namespace Ecom.DTOs.Order
{
    public class OrderDto
    {
        public int OrderId { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public string? PaymentMethod { get; set; }
        public AddressDto? ShippingAddress { get; set; }
        public List<OrderItemDto> Items { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    
    public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
}
    
    public class CreateOrderDto
    {
        public int AddressId { get; set; }
        public string PaymentMethod { get; set; }
    }
    
    public class UpdateOrderStatusDto
    {
        public string? Status { get; set; }
        public string? PaymentStatus { get; set; }
    }

public class OrderHistoryDto
{
    public int OrderId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; }
    public string PaymentStatus { get; set; }
    public string? PaymentReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public AddressDto? ShippingAddress { get; set; }  
    public List<OrderItemDto> Items { get; set; }
}
}