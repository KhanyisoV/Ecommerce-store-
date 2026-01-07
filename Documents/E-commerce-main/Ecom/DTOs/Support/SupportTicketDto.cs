namespace Ecom.DTOs.Support
{
    public class SupportTicketDto
    {
        public int TicketId { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public string Status { get; set; }
        public string Priority { get; set; }
        public string UserName { get; set; }
        public string UserEmail { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
    
    public class CreateSupportTicketDto
    {
        public string Subject { get; set; }
        public string Message { get; set; }
        public string Priority { get; set; } = "medium";
    }
    
    public class UpdateSupportTicketDto
    {
        public string? Status { get; set; }
        public string? Priority { get; set; }
    }
}