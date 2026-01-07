using System.ComponentModel.DataAnnotations;

namespace Ecom.Models
{
    public class Address
    {
        [Key]
        public int AddressId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [MaxLength(50)]
        public string? AddressType { get; set; } // "home", "work", "other"
        
        [Required]
        public string AddressLine1 { get; set; }
        
        public string? AddressLine2 { get; set; }
        
        [Required]
        public string City { get; set; }
        
        [Required]
        public string State { get; set; }
        
        [Required]
        public string PostalCode { get; set; }
        
        [Required]
        public string Country { get; set; }
        
        public bool IsDefault { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation Properties
        public virtual User User { get; set; }
        public virtual ICollection<Order> Orders { get; set; }
    }
}