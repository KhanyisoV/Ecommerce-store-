using Ecom.Data;
using Ecom.Models;
using Ecom.DTOs.Wishlist;
using Microsoft.EntityFrameworkCore;

namespace Ecom.Services
{
    public class WishlistService : IWishlistService
    {
        private readonly ApplicationDbContext _context;

        // Constructor injection - ASP.NET gives us the DbContext
        public WishlistService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all wishlist items for a user
        public async Task<WishlistSummaryDto> GetWishlistAsync(int userId)
        {
            var items = await _context.WishlistItems
                .Include(w => w.Product)  // Join with Products table
                .Where(w => w.UserId == userId)  // Only this user's items
                .Select(w => new WishlistItemDto  // Transform to DTO
                {
                    WishlistItemId = w.WishlistItemId,
                    ProductId = w.ProductId,
                    ProductName = w.Product.Name,
                    Price = w.Product.Price,
                    ImageUrl = w.Product.ImageUrl,
                    AddedAt = w.AddedAt,
                    IsInStock = w.Product.StockQuantity > 0
                })
                .ToListAsync();

            return new WishlistSummaryDto
            {
                UserId = userId,
                Items = items,
                TotalItems = items.Count,
                TotalValue = items.Sum(i => i.Price)
            };
        }

        // Add item to wishlist
        public async Task<WishlistSummaryDto> AddToWishlistAsync(int userId, AddToWishlistDto dto)
        {
            // Check if product exists
            var product = await _context.Products.FindAsync(dto.ProductId);
            if (product == null)
                throw new Exception("Product not found");

            // Check if already in wishlist
            var existingItem = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == dto.ProductId);

            if (existingItem != null)
                throw new Exception("Product already in wishlist");

            // Add new wishlist item
            var wishlistItem = new WishlistItem
            {
                UserId = userId,
                ProductId = dto.ProductId
            };

            _context.WishlistItems.Add(wishlistItem);
            await _context.SaveChangesAsync();

            // Return updated wishlist
            return await GetWishlistAsync(userId);
        }

        // Remove item from wishlist
        public async Task<WishlistSummaryDto> RemoveFromWishlistAsync(int userId, int productId)
        {
            var item = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);

            if (item == null)
                throw new Exception("Item not found in wishlist");

            _context.WishlistItems.Remove(item);
            await _context.SaveChangesAsync();

            return await GetWishlistAsync(userId);
        }

        // Clear entire wishlist
        public async Task ClearWishlistAsync(int userId)
        {
            var items = await _context.WishlistItems
                .Where(w => w.UserId == userId)
                .ToListAsync();

            _context.WishlistItems.RemoveRange(items);
            await _context.SaveChangesAsync();
        }
    }
}