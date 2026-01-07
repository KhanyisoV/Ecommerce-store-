using System.ComponentModel.DataAnnotations;

namespace Ecom.Models
{
    public class ProductImage
    {
        [Key]
        public int ProductImageId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        [Required]
        [MaxLength(500)]
        public string ImageUrl { get; set; }
        
        public int DisplayOrder { get; set; } = 0;
        
        public bool IsPrimary { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation Property
        public virtual Product Product { get; set; }
    }
}