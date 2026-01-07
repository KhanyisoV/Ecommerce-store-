namespace Ecom.DTOs.Wishlist
{
    public class WishlistItemDto
    {
        public int WishlistItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsInStock { get; set; }
        public DateTime AddedAt { get; set; }
    }
    
    public class AddToWishlistDto
    {
        public int ProductId { get; set; }
    }
    
    // THIS CLASS MUST BE HERE:
    public class WishlistSummaryDto
    {
        public int UserId { get; set; }
        public List<WishlistItemDto> Items { get; set; } = new List<WishlistItemDto>();
        public int TotalItems { get; set; }
        public decimal TotalValue { get; set; }
    }
}