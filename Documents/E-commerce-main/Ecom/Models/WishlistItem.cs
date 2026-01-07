using System.ComponentModel.DataAnnotations;

namespace Ecom.Models
{
    public class WishlistItem
    {
        [Key]
        public int WishlistItemId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation Properties
        public virtual User User { get; set; }
        public virtual Product Product { get; set; }
    }
}