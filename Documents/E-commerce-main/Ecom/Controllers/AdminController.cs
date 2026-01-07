using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ecom.Data;
using Ecom.Models;
using System.Security.Cryptography;

namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin")]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // DTOs
        public class ProductAnalyticsDto
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public int TotalOrders { get; set; }
            public int TotalQuantitySold { get; set; }
            public decimal TotalRevenue { get; set; }
        }

        public class DashboardStatsDto
        {
            public int TotalUsers { get; set; }
            public int TotalProducts { get; set; }
            public int TotalOrders { get; set; }
            public decimal TotalRevenue { get; set; }
            public int PendingOrders { get; set; }
            public int OpenTickets { get; set; }
            public List<ProductAnalyticsDto> TopSellingProducts { get; set; } = new();
            public List<ProductAnalyticsDto> LeastSellingProducts { get; set; } = new();
        }

        public class UserDto
        {
            public int UserId { get; set; }
            public string Email { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string LastName { get; set; } = string.Empty;
            public string? Phone { get; set; }
            public string Role { get; set; } = "user";
            public DateTime CreatedAt { get; set; }
        }

        public class UpdateUserRoleDto
        {
            public string Role { get; set; } = "user";
        }

        public class CreateUserDto
        {
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string FirstName { get; set; } = string.Empty;
            public string LastName { get; set; } = string.Empty;
            public string? Phone { get; set; }
            public string? Role { get; set; } = "user";
        }

        // Test endpoint
        [AllowAnonymous]
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { 
                message = "Admin controller is working!", 
                timestamp = DateTime.UtcNow,
                usersCount = _context.Users.Count()
            });
        }
        [HttpGet("orders/{orderId}")]
        public async Task<ActionResult> GetOrderDetails(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Address)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                        .ThenInclude(p => p.ProductImages)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
                return NotFound();

            var result = new
            {
                OrderId = order.OrderId,
                UserId = order.UserId,
                UserName = $"{order.User.FirstName} {order.User.LastName}",
                UserEmail = order.User.Email,
                UserPhone = order.User.Phone,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                PaymentStatus = order.PaymentStatus,
                CreatedAt = order.CreatedAt,
                ShippingAddress = order.Address != null ? new
                {
                    Street = order.Address.AddressLine1,
                    City = order.Address.City,
                    State = order.Address.State,
                    PostalCode = order.Address.PostalCode,
                    Country = order.Address.Country
                } : null,
                Items = order.OrderItems.Select(oi => new
                {
                    ProductId = oi.ProductId,
                    ProductName = oi.Product.Name,
                    Quantity = oi.Quantity,
                    PriceAtPurchase = oi.PriceAtPurchase,
                    ImageUrl = oi.Product.ProductImages
                        .OrderBy(img => img.DisplayOrder)
                        .Select(img => img.ImageUrl)
                        .FirstOrDefault()
                }).ToList()
            };

            return Ok(result);
        }
        [HttpGet("dashboard")]
        public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats()
        {
            try
            {
                var totalUsers = await _context.Users.CountAsync();
                var totalProducts = await _context.Products.CountAsync(p => p.IsActive);
                var totalOrders = await _context.Orders.CountAsync();
                var totalRevenue = await _context.Orders
                    .Where(o => o.PaymentStatus == "completed")
                    .SumAsync(o => o.TotalAmount);
                var pendingOrders = await _context.Orders.CountAsync(o => o.Status == "pending");
                var openTickets = await _context.SupportTickets.CountAsync(t => t.Status == "open");

                var stats = new DashboardStatsDto
                {
                    TotalUsers = totalUsers,
                    TotalProducts = totalProducts,
                    TotalOrders = totalOrders,
                    TotalRevenue = totalRevenue,
                    PendingOrders = pendingOrders,
                    OpenTickets = openTickets,
                    TopSellingProducts = new List<ProductAnalyticsDto>(),
                    LeastSellingProducts = new List<ProductAnalyticsDto>()
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching dashboard stats", error = ex.Message });
            }
        }

        [HttpGet("users")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
        {
            try
            {
                var users = await _context.Users
                    .Select(u => new UserDto
                    {
                        UserId = u.UserId,
                        Email = u.Email,
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                        Phone = u.Phone,
                        Role = u.Role,
                        CreatedAt = u.CreatedAt
                    })
                    .OrderBy(u => u.UserId)
                    .ToListAsync();

                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching users", error = ex.Message });
            }
        }

        [HttpPost("users")]
        public async Task<ActionResult> CreateUser([FromBody] CreateUserDto createDto)
        {
            try
            {
                // Check if email already exists
                if (await _context.Users.AnyAsync(u => u.Email.ToLower() == createDto.Email.ToLower()))
                {
                    return BadRequest(new { message = "Email already exists" });
                }

                // Create password hash using PBKDF2 (same as AuthController)
                CreatePasswordHash(createDto.Password, out byte[] passwordHash, out byte[] passwordSalt);

                var user = new User
                {
                    Email = createDto.Email.ToLower().Trim(),
                    FirstName = createDto.FirstName,
                    LastName = createDto.LastName,
                    Phone = createDto.Phone,
                    Role = createDto.Role ?? "user",
                    PasswordHash = passwordHash,
                    PasswordSalt = passwordSalt,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return Ok(new { 
                    message = "User created successfully",
                    user = new 
                    {
                        user.UserId,
                        user.Email,
                        user.FirstName,
                        user.LastName,
                        user.Phone,
                        user.Role,
                        user.CreatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error creating user", error = ex.Message });
            }
        }

        [HttpPut("users/{userId}/role")]
        public async Task<ActionResult> UpdateUserRole(int userId, [FromBody] UpdateUserRoleDto updateDto)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                if (updateDto.Role != "user" && updateDto.Role != "admin")
                {
                    return BadRequest(new { message = "Invalid role. Role must be 'user' or 'admin'" });
                }

                user.Role = updateDto.Role;
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return Ok(new { message = "User role updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating user role", error = ex.Message });
            }
        }

        [HttpDelete("users/{userId}")]
        public async Task<ActionResult> DeleteUser(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                // Prevent deleting admin users for safety
                if (user.Role == "admin")
                {
                    return BadRequest(new { message = "Cannot delete admin users" });
                }

                // Simple delete - remove complex constraint checking that might be causing issues
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                return Ok(new { message = "User deleted successfully" });
            }
            catch (DbUpdateException dbEx)
            {
                // If there are foreign key constraints, provide a helpful message
                return BadRequest(new { 
                    message = "Cannot delete user. User may have existing orders, cart items, or other related data.",
                    error = dbEx.InnerException?.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error deleting user", error = ex.Message });
            }
        }

        // Password hashing method using PBKDF2 (same as AuthController)
        private void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
        {
            passwordSalt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(passwordSalt);
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, passwordSalt, 10000, HashAlgorithmName.SHA256))
            {
                passwordHash = pbkdf2.GetBytes(32);
            }
        }

        // Debug endpoint to help troubleshoot
        [HttpGet("debug-user/{userId}")]
        public async Task<ActionResult> DebugUser(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                return Ok(new {
                    userId = user.UserId,
                    email = user.Email,
                    role = user.Role,
                    firstName = user.FirstName,
                    lastName = user.LastName,
                    createdAt = user.CreatedAt,
                    hashLength = user.PasswordHash?.Length ?? 0,
                    saltLength = user.PasswordSalt?.Length ?? 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error debugging user", error = ex.Message });
            }
        }

        // Add after your existing methods, before the closing brace of AdminController class

[HttpGet("orders")]
public async Task<ActionResult<List<AdminOrderDto>>> GetAllOrders()
{
    try
    {
        var orders = await _context.Orders
            .Include(o => o.User)
            .Include(o => o.Address)
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new AdminOrderDto
            {
                OrderId = o.OrderId,
                UserId = o.UserId,
                UserName = o.User.FirstName + " " + o.User.LastName,
                UserEmail = o.User.Email,
                TotalAmount = o.TotalAmount,
                Status = o.Status,
                PaymentStatus = o.PaymentStatus,
                PaymentReference = o.PaymentReference,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt,
                ItemCount = o.OrderItems.Count
            })
            .ToListAsync();

        return Ok(orders);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = "Error fetching orders", error = ex.Message });
    }
}

[HttpPut("orders/{orderId}/status")]
public async Task<ActionResult> UpdateOrderStatus(int orderId, [FromBody] UpdateOrderStatusDto dto)
{
    try
    {
        var order = await _context.Orders.FindAsync(orderId);
        
        if (order == null)
            return NotFound(new { message = "Order not found" });

        if (!string.IsNullOrEmpty(dto.Status))
            order.Status = dto.Status.ToLower();
            
        if (!string.IsNullOrEmpty(dto.PaymentStatus))
            order.PaymentStatus = dto.PaymentStatus.ToLower();

        order.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { 
            message = "Order status updated successfully", 
            orderId = order.OrderId,
            status = order.Status,
            paymentStatus = order.PaymentStatus
        });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = "Error updating order status", error = ex.Message });
    }
}
    }
}

// Add these DTOs with your other DTOs at the top of the AdminController class

public class AdminOrderDto
{
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string? PaymentReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int ItemCount { get; set; }
}

public class UpdateOrderStatusDto
{
    public string? Status { get; set; }
    public string? PaymentStatus { get; set; }
}