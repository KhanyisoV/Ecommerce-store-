using Ecom.DTOs.Wishlist;


namespace Ecom.Services
{
    public interface IWishlistService
    {
        Task<WishlistSummaryDto> GetWishlistAsync(int userId);
        Task<WishlistSummaryDto> AddToWishlistAsync(int userId, AddToWishlistDto dto);
        Task<WishlistSummaryDto> RemoveFromWishlistAsync(int userId, int productId);
        Task ClearWishlistAsync(int userId);
    }
}