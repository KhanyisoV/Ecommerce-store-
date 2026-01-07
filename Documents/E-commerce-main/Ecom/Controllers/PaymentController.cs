using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Ecom.Data;
using Ecom.Models;
using Ecom.DTOs.Payment;
using Ecom.Services;

namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/auth/payment")]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public PaymentController(
            IPaymentService paymentService,
            ApplicationDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _paymentService = paymentService;
            _context = context;
            _httpClient = httpClientFactory.CreateClient();
            _configuration = configuration;
            
            // Set Paystack authorization header
            var paystackSecretKey = _configuration["Paystack:SecretKey"];
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {paystackSecretKey}");
        }

        public class InitializePaymentDto
        {
            public string Email { get; set; } = string.Empty;
            public string CallbackUrl { get; set; } = string.Empty;
            public int AddressId { get; set; }
        }

        public class PaystackInitializeResponse
        {
            public bool Status { get; set; }
            public string Message { get; set; } = string.Empty;
            public PaystackData Data { get; set; } = new();
        }

        public class PaystackData
        {
            public string AuthorizationUrl { get; set; } = string.Empty;
            public string AccessCode { get; set; } = string.Empty;
            public string Reference { get; set; } = string.Empty;
        }

        [HttpPost("initialize")]
        public async Task<ActionResult> InitializePayment(InitializePaymentDto request)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                // Get cart items
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null || !cart.CartItems.Any())
                {
                    return BadRequest(new { message = "Cart is empty" });
                }

                // Verify address belongs to user
                var address = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == request.AddressId && a.UserId == userId);

                if (address == null)
                {
                    return BadRequest(new { message = "Invalid address" });
                }

                // Calculate total
                decimal totalAmount = cart.CartItems.Sum(ci => ci.Quantity * ci.Product.Price);

                // Create order with shipping address
                var order = new Order
                {
                    UserId = userId,
                    TotalAmount = totalAmount,
                    Status = "pending",
                    PaymentStatus = "pending",
                    AddressId = request.AddressId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    OrderItems = cart.CartItems.Select(ci => new OrderItem
                    {
                        ProductId = ci.ProductId,
                        Quantity = ci.Quantity,
                        Price = ci.Product.Price
                    }).ToList()
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // Initialize Paystack payment
                var paystackRequest = new
                {
                    email = request.Email,
                    amount = (int)(totalAmount * 100), // Convert to kobo/cents
                    callback_url = request.CallbackUrl,
                    metadata = new
                    {
                        order_id = order.OrderId,
                        user_id = userId
                    }
                };

                var json = JsonSerializer.Serialize(paystackRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var paystackResponse = await _httpClient.PostAsync(
                    "https://api.paystack.co/transaction/initialize",
                    content
                );

                var responseString = await paystackResponse.Content.ReadAsStringAsync();

                if (!paystackResponse.IsSuccessStatusCode)
                {
                    return BadRequest(new { message = "Payment initialization failed", details = responseString });
                }

                var paystackResult = JsonSerializer.Deserialize<PaystackInitializeResponse>(responseString);

                if (paystackResult == null || paystackResult.Data == null)
                {
                    return BadRequest(new { message = "Invalid response from payment gateway" });
                }

                // Update order with payment reference
                order.PaymentReference = paystackResult.Data.Reference;
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    authorizationUrl = paystackResult.Data.AuthorizationUrl,
                    reference = paystackResult.Data.Reference
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("verify/{reference}")]
        public async Task<ActionResult<PaymentVerificationResponseDto>> VerifyPayment(string reference)
        {
            try
            {
                var result = await _paymentService.VerifyPayment(reference);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}