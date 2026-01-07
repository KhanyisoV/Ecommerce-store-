using System.ComponentModel.DataAnnotations;

namespace Ecom.Models
{
    public class SupportTicket
    {
        [Key]
        public int TicketId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        [MaxLength(255)]
        public string Subject { get; set; }
        
        [Required]
        public string Message { get; set; }
        
        [Required]
        public string Status { get; set; } = "open"; // open, in_progress, resolved, closed
        
        [Required]
        public string Priority { get; set; } = "medium"; // low, medium, high
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation Properties
        public virtual User User { get; set; }
    }
}