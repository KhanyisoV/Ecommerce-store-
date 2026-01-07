namespace Ecom.DTOs.Cart
{
    public class CartItemDto
    {
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
        public int StockQuantity { get; set; }
    }
    
    public class AddToCartDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }
    
    public class UpdateCartItemDto
    {
        public int Quantity { get; set; }
    }
    
    public class CartSummaryDto
    {
        public List<CartItemDto> Items { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalItems { get; set; }
    }
}