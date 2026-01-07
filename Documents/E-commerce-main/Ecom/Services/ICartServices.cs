using Ecom.DTOs.Cart;

namespace Ecom.Services
{
    public interface ICartService
    {
        Task<CartSummaryDto> GetCartAsync(int userId);
        Task<CartSummaryDto> AddToCartAsync(int userId, AddToCartDto dto);
        Task<CartSummaryDto> UpdateCartItemAsync(int userId, int productId, int quantity);
        Task<CartSummaryDto> RemoveFromCartAsync(int userId, int productId);
        Task ClearCartAsync(int userId);
    }
}