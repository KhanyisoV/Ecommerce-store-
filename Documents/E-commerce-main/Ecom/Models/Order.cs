using System.ComponentModel.DataAnnotations;

namespace Ecom.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        public int? AddressId { get; set; }
        
        [Required]
        public decimal TotalAmount { get; set; }
        
        [Required]
        public string Status { get; set; } = "pending"; // pending, processing, shipped, delivered, cancelled
        
        [Required]
        public string PaymentStatus { get; set; } = "pending"; // pending, completed, failed, refunded
        
        public string? PaymentMethod { get; set; }
        public string? PaymentReference { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation Properties
        public virtual User User { get; set; }
        public virtual Address? Address { get; set; }
        public virtual ICollection<OrderItem> OrderItems { get; set; }
    }
}
