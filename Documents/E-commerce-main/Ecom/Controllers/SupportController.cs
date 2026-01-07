using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ecom.Data;
using Ecom.Models;
using Ecom.DTOs.Support;
using System.Security.Claims;

namespace EcommerceAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SupportController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SupportController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SupportTicketDto>>> GetMyTickets()
        {
            var userId = GetUserId();
            var tickets = await _context.SupportTickets
                .Include(t => t.User)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new SupportTicketDto
                {
                    TicketId = t.TicketId,
                    Subject = t.Subject,
                    Message = t.Message,
                    Status = t.Status,
                    Priority = t.Priority,
                    UserName = $"{t.User.FirstName} {t.User.LastName}",
                    UserEmail = t.User.Email,
                    CreatedAt = t.CreatedAt,
                    UpdatedAt = t.UpdatedAt
                }).ToListAsync();

            return Ok(tickets);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SupportTicketDto>> GetTicket(int id)
        {
            var userId = GetUserId();
            var ticket = await _context.SupportTickets
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TicketId == id && t.UserId == userId);

            if (ticket == null)
                return NotFound();

            var dto = new SupportTicketDto
            {
                TicketId = ticket.TicketId,
                Subject = ticket.Subject,
                Message = ticket.Message,
                Status = ticket.Status,
                Priority = ticket.Priority,
                UserName = $"{ticket.User.FirstName} {ticket.User.LastName}",
                UserEmail = ticket.User.Email,
                CreatedAt = ticket.CreatedAt,
                UpdatedAt = ticket.UpdatedAt
            };

            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<SupportTicketDto>> CreateTicket(CreateSupportTicketDto dto)
        {
            var userId = GetUserId();

            var ticket = new SupportTicket
            {
                UserId = userId,
                Subject = dto.Subject,
                Message = dto.Message,
                Priority = dto.Priority,
                Status = "open"
            };

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTicket), new { id = ticket.TicketId }, ticket);
        }

        [Authorize(Roles = "admin")]
        [HttpGet("all")]
        public async Task<ActionResult<IEnumerable<SupportTicketDto>>> GetAllTickets(
            [FromQuery] string? status,
            [FromQuery] string? priority)
        {
            var query = _context.SupportTickets
                .Include(t => t.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(t => t.Status == status);

            if (!string.IsNullOrEmpty(priority))
                query = query.Where(t => t.Priority == priority);

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new SupportTicketDto
                {
                    TicketId = t.TicketId,
                    Subject = t.Subject,
                    Message = t.Message,
                    Status = t.Status,
                    Priority = t.Priority,
                    UserName = $"{t.User.FirstName} {t.User.LastName}",
                    UserEmail = t.User.Email,
                    CreatedAt = t.CreatedAt,
                    UpdatedAt = t.UpdatedAt
                }).ToListAsync();

            return Ok(tickets);
        }

        [Authorize(Roles = "admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTicket(int id, UpdateSupportTicketDto dto)
        {
            var ticket = await _context.SupportTickets.FindAsync(id);
            if (ticket == null)
                return NotFound();

            if (dto.Status != null) ticket.Status = dto.Status;
            if (dto.Priority != null) ticket.Priority = dto.Priority;

            ticket.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}