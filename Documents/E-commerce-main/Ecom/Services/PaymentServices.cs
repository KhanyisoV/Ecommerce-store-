using System.Text;
using System.Text.Json;
using Ecom.Data;
using Ecom.DTOs.Payment;
using Microsoft.EntityFrameworkCore;
using Ecom.Models;

namespace Ecom.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private readonly string _paystackSecretKey;

        public PaymentService(ApplicationDbContext context, IConfiguration configuration, HttpClient httpClient)
        {
            _context = context;
            _configuration = configuration;
            _httpClient = httpClient;
            _paystackSecretKey = configuration["Paystack:SecretKey"] ?? throw new Exception("Paystack secret key not configured");
        }

        public async Task<PaymentResponseDto> InitializePayment(int userId, InitializePaymentDto dto)
        {
            try
            {
                // Get user's cart
                var cartItems = await _context.CartItems
                    .Include(c => c.Product)
                    .Where(c => c.UserId == userId)
                    .ToListAsync();

                if (!cartItems.Any())
                {
                    throw new Exception("Cart is empty");
                }

                // Calculate total amount (Paystack expects amount in kobo/cents)
                var totalAmount = cartItems.Sum(c => c.Product.Price * c.Quantity);
                var amountInKobo = (int)(totalAmount * 100); // Convert to kobo

                // Generate unique reference
                var reference = $"ORDER-{userId}-{DateTime.UtcNow.Ticks}";

                // Prepare Paystack request
                var requestData = new
                {
                    email = dto.Email,
                    amount = amountInKobo,
                    reference = reference,
                    callback_url = dto.CallbackUrl ?? "http://localhost:3000/payment/callback"
                };

                var json = JsonSerializer.Serialize(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Make request to Paystack
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_paystackSecretKey}");

                var response = await _httpClient.PostAsync("https://api.paystack.co/transaction/initialize", content);
                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Paystack API error: {responseString}");
                }

                var paystackResponse = JsonSerializer.Deserialize<JsonElement>(responseString);

                return new PaymentResponseDto
                {
                    Status = paystackResponse.GetProperty("status").GetBoolean(),
                    Message = paystackResponse.GetProperty("message").GetString() ?? "",
                    AuthorizationUrl = paystackResponse.GetProperty("data").GetProperty("authorization_url").GetString() ?? "",
                    AccessCode = paystackResponse.GetProperty("data").GetProperty("access_code").GetString() ?? "",
                    Reference = reference
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Payment initialization failed: {ex.Message}");
            }
        }

        public async Task<PaymentVerificationResponseDto> VerifyPayment(string reference)
{
    try
    {
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_paystackSecretKey}");

        var response = await _httpClient.GetAsync($"https://api.paystack.co/transaction/verify/{reference}");
        var responseString = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Paystack verification error: {responseString}");
        }

        var paystackResponse = JsonSerializer.Deserialize<JsonElement>(responseString);
        var data = paystackResponse.GetProperty("data");

        var amount = data.GetProperty("amount").GetInt32() / 100.0m;
        var status = data.GetProperty("status").GetString();

        // If payment successful, create order and clear cart
        if (status == "success")
        {
            // Extract userId from reference (format: ORDER-{userId}-{ticks})
            var refParts = reference.Split('-');
            if (refParts.Length >= 2 && int.TryParse(refParts[1], out int userId))
            {
                // Get cart with items
                var cartItems = await _context.CartItems
                .Include(ci => ci.Product)
                .Where(ci => ci.UserId == userId)
                .ToListAsync();

            if (cartItems.Any())
            {
                // Create order
                var order = new Order
                    {
                        UserId = userId,
                        TotalAmount = amount,
                        Status = "pending",
                        PaymentStatus = "paid",
                        PaymentReference = reference,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Orders.Add(order);

                    // Create order items from cart
                    foreach (var cartItem in cartItems)
                    {
                        var orderItem = new OrderItem
                        {
                            Order = order,
                            ProductId = cartItem.ProductId,
                            Quantity = cartItem.Quantity,
                            Price = cartItem.Product.Price
                        };
                        _context.OrderItems.Add(orderItem);

                        // Update product stock
                        cartItem.Product.StockQuantity -= cartItem.Quantity;
                    }

                    // Clear cart items
                    _context.CartItems.RemoveRange(cartItems);
                    
                    await _context.SaveChangesAsync();
                }
            }
        }

        return new PaymentVerificationResponseDto
        {
            Status = paystackResponse.GetProperty("status").GetBoolean(),
            Message = paystackResponse.GetProperty("message").GetString() ?? "",
            Amount = amount,
            Reference = reference,
            PaymentStatus = status ?? ""
        };
    }
    catch (Exception ex)
    {
        throw new Exception($"Payment verification failed: {ex.Message}");
    }
}
    }
}