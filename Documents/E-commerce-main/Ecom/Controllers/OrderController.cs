using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Ecom.Data;
using Ecom.DTOs.Order;
using Ecom.DTOs.Address;


namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/auth/orders")]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public OrderController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<OrderHistoryDto>>> GetUserOrders()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var orders = await _context.Orders
                    .Where(o => o.UserId == userId)
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .OrderByDescending(o => o.CreatedAt)
                    .Select(o => new OrderHistoryDto
                    {
                        OrderId = o.OrderId,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status,
                        PaymentStatus = o.PaymentStatus,
                        PaymentReference = o.PaymentReference,
                        CreatedAt = o.CreatedAt,
                        ShippingAddress = o.Address != null ? new AddressDto
                        {
                            AddressId = o.Address.AddressId,
                            Street = o.Address.AddressLine1,
                            City = o.Address.City,
                            State = o.Address.State,
                            PostalCode = o.Address.PostalCode,
                            Country = o.Address.Country
                        } : null,
                        Items = o.OrderItems.Select(oi => new OrderItemDto
                        {
                            ProductId = oi.ProductId,
                            ProductName = oi.Product.Name,
                            Quantity = oi.Quantity,
                            Price = oi.Price,
                            ImageUrl = oi.Product.ImageUrl
                        }).ToList()
                    })
                    .ToListAsync();

                return Ok(orders);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult<OrderHistoryDto>> GetOrderDetails(int orderId)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var order = await _context.Orders
                    .Where(o => o.OrderId == orderId && o.UserId == userId)
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .Select(o => new OrderHistoryDto
                    {
                        OrderId = o.OrderId,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status,
                        PaymentStatus = o.PaymentStatus,
                        PaymentReference = o.PaymentReference,
                        CreatedAt = o.CreatedAt,
                        ShippingAddress = o.Address != null ? new AddressDto
                        {
                            AddressId = o.Address.AddressId,
                            Street = o.Address.AddressLine1,
                            City = o.Address.City,
                            State = o.Address.State,
                            PostalCode = o.Address.PostalCode,
                            Country = o.Address.Country
                        } : null,
                        Items = o.OrderItems.Select(oi => new OrderItemDto
                        {
                            ProductId = oi.ProductId,
                            ProductName = oi.Product.Name,
                            Quantity = oi.Quantity,
                            Price = oi.Price,
                            ImageUrl = oi.Product.ImageUrl
                        }).ToList()
                    })
                    .FirstOrDefaultAsync();

                if (order == null)
                {
                    return NotFound(new { message = "Order not found" });
                }

                return Ok(order);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}