using Ecom.Data; // Your DbContext namespace
using Ecom.Models; // Your models namespace
using Ecom.DTOs.Cart;
using Microsoft.EntityFrameworkCore;

namespace Ecom.Services
{
    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _context; // Use your DbContext name
        
        public CartService(ApplicationDbContext context)
        {
            _context = context;
        }
        
        public async Task<CartSummaryDto> GetCartAsync(int userId)
        {
            var cartItems = await _context.CartItems
                .Include(ci => ci.Product)
                .Where(ci => ci.UserId == userId)
                .Select(ci => new CartItemDto
                {
                    CartItemId = ci.CartItemId,
                    ProductId = ci.ProductId,
                    ProductName = ci.Product.Name,
                    Price = ci.Product.Price,
                    ImageUrl = ci.Product.ImageUrl,
                    Quantity = ci.Quantity,
                    Subtotal = ci.Product.Price * ci.Quantity,
                    StockQuantity = ci.Product.StockQuantity
                })
                .ToListAsync();
            
            return new CartSummaryDto
            {
                Items = cartItems,
                TotalAmount = cartItems.Sum(item => item.Subtotal),
                TotalItems = cartItems.Sum(item => item.Quantity)
            };
        }
        
        public async Task<CartSummaryDto> AddToCartAsync(int userId, AddToCartDto dto)
        {
            var product = await _context.Products.FindAsync(dto.ProductId);
            if (product == null)
                throw new Exception("Product not found");
            
            if (product.StockQuantity < dto.Quantity)
                throw new Exception("Insufficient stock");
            
            var existingCartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.ProductId == dto.ProductId);
            
            if (existingCartItem != null)
            {
                existingCartItem.Quantity += dto.Quantity;
                if (existingCartItem.Quantity > product.StockQuantity)
                    throw new Exception("Insufficient stock");
            }
            else
            {
                var cartItem = new CartItem
                {
                    UserId = userId,
                    ProductId = dto.ProductId,
                    Quantity = dto.Quantity
                };
                _context.CartItems.Add(cartItem);
            }
            
            await _context.SaveChangesAsync();
            return await GetCartAsync(userId);
        }
        
        public async Task<CartSummaryDto> UpdateCartItemAsync(int userId, int productId, int quantity)
        {
            if (quantity < 1)
                throw new Exception("Quantity must be at least 1");
            
            var cartItem = await _context.CartItems
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.ProductId == productId);
            
            if (cartItem == null)
                throw new Exception("Cart item not found");
            
            if (quantity > cartItem.Product.StockQuantity)
                throw new Exception("Insufficient stock");
            
            cartItem.Quantity = quantity;
            await _context.SaveChangesAsync();
            
            return await GetCartAsync(userId);
        }
        
        public async Task<CartSummaryDto> RemoveFromCartAsync(int userId, int productId)
        {
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.ProductId == productId);
            
            if (cartItem == null)
                throw new Exception("Cart item not found");
            
            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();
            
            return await GetCartAsync(userId);
        }
        
        public async Task ClearCartAsync(int userId)
        {
            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == userId)
                .ToListAsync();
            
            _context.CartItems.RemoveRange(cartItems);
            await _context.SaveChangesAsync();
        }
    }
}