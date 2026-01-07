using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Ecom.Data;
using Ecom.Models;
using Ecom.DTOs.Address;

namespace Ecom.Controllers
{
    [ApiController]
    [Route("api/auth/addresses")]
    [Authorize]
    public class AddressController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AddressController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<ActionResult<AddressDto>> CreateAddress(CreateAddressDto request)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var address = new Address
                {
                    UserId = userId,
                    AddressLine1 = request.Street,
                    City = request.City,
                    State = request.State,
                    PostalCode = request.PostalCode,
                    Country = request.Country,
                    IsDefault = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Addresses.Add(address);
                await _context.SaveChangesAsync();

                var response = new AddressDto
                {
                    AddressId = address.AddressId,
                    Street = address.AddressLine1,
                    City = address.City,
                    State = address.State,
                    PostalCode = address.PostalCode,
                    Country = address.Country,
                    IsDefault = address.IsDefault
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<List<AddressDto>>> GetUserAddresses()
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var addresses = await _context.Addresses
                    .Where(a => a.UserId == userId)
                    .Select(a => new AddressDto
                    {
                        AddressId = a.AddressId,
                        Street = a.AddressLine1,
                        City = a.City,
                        State = a.State,
                        PostalCode = a.PostalCode,
                        Country = a.Country,
                        IsDefault = a.IsDefault
                    })
                    .ToListAsync();

                return Ok(addresses);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<AddressDto>> UpdateAddress(int id, CreateAddressDto request)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var address = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == id && a.UserId == userId);

                if (address == null)
                {
                    return NotFound(new { message = "Address not found" });
                }

                address.AddressLine1 = request.Street;
                address.City = request.City;
                address.State = request.State;
                address.PostalCode = request.PostalCode;
                address.Country = request.Country;

                await _context.SaveChangesAsync();

                var response = new AddressDto
                {
                    AddressId = address.AddressId,
                    Street = address.AddressLine1,
                    City = address.City,
                    State = address.State,
                    PostalCode = address.PostalCode,
                    Country = address.Country,
                    IsDefault = address.IsDefault
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteAddress(int id)
        {
            try
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

                var address = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.AddressId == id && a.UserId == userId);

                if (address == null)
                {
                    return NotFound(new { message = "Address not found" });
                }

                _context.Addresses.Remove(address);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Address deleted successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}