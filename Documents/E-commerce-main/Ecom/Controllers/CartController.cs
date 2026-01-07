using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ecom.Data;
using Ecom.Models;
using Ecom.DTOs.Cart;
using Ecom.Services;  
using Microsoft.AspNetCore.Cors; 
using System.Security.Claims;


namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/auth/cart")]  // ← FIXED: Remove [controller]
    [Authorize]
    [EnableCors("AllowReact")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;
        
        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }
        
        // GET: api/auth/cart
        [HttpGet]
        public async Task<ActionResult<CartSummaryDto>> GetCart()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var cart = await _cartService.GetCartAsync(userId);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        
        // POST: api/auth/cart
        [HttpPost]
        public async Task<ActionResult<CartSummaryDto>> AddToCart([FromBody] AddToCartDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var cart = await _cartService.AddToCartAsync(userId, dto);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        
        // PUT: api/auth/cart
        [HttpPut]
        public async Task<ActionResult<CartSummaryDto>> UpdateCartItem([FromBody] UpdateCartItemDto dto, [FromQuery] int productId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var cart = await _cartService.UpdateCartItemAsync(userId, productId, dto.Quantity);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        
        // DELETE: api/auth/cart/{productId}
        [HttpDelete("{productId}")]
        public async Task<ActionResult<CartSummaryDto>> RemoveFromCart(int productId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var cart = await _cartService.RemoveFromCartAsync(userId, productId);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        
        // DELETE: api/auth/cart
        [HttpDelete]
        public async Task<ActionResult> ClearCart()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                await _cartService.ClearCartAsync(userId);
                return Ok(new { message = "Cart cleared successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}