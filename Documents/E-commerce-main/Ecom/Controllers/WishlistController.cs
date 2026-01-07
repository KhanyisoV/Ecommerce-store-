using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ecom.Data;
using Ecom.Models;
using Ecom.DTOs.Wishlist;
using Ecom.Services;  
using Microsoft.AspNetCore.Cors; 
using System.Security.Claims;


namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/auth/wishlist")]  // Base route
    [Authorize]  // Requires JWT token
    public class WishlistController : ControllerBase
    {
        private readonly IWishlistService _wishlistService;
        
        public WishlistController(IWishlistService wishlistService)
        {
            _wishlistService = wishlistService;
        }
        
        // GET: api/auth/wishlist
        [HttpGet]
        public async Task<ActionResult<WishlistSummaryDto>> GetWishlist()
        {
            try
            {
                // Extract user ID from JWT token
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var wishlist = await _wishlistService.GetWishlistAsync(userId);
                return Ok(wishlist);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        
        // POST: api/auth/wishlist
        [HttpPost]
        public async Task<ActionResult<WishlistSummaryDto>> AddToWishlist([FromBody] AddToWishlistDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var wishlist = await _wishlistService.AddToWishlistAsync(userId, dto);
                return Ok(wishlist);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        
        // DELETE: api/auth/wishlist/{productId}
        [HttpDelete("{productId}")]
        public async Task<ActionResult<WishlistSummaryDto>> RemoveFromWishlist(int productId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var wishlist = await _wishlistService.RemoveFromWishlistAsync(userId, productId);
                return Ok(wishlist);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        
        // DELETE: api/auth/wishlist
        [HttpDelete]
        public async Task<ActionResult> ClearWishlist()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                await _wishlistService.ClearWishlistAsync(userId);
                return Ok(new { message = "Wishlist cleared" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
