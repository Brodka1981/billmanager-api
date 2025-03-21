using BillManagerApi.Data;
using BillManagerApi.DTO;
using BillManagerApi.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BillManagerApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BillsController : ControllerBase
    {
        private readonly BillContext _context;

        public BillsController(BillContext context)
        {
            _context = context;
        }

        [HttpGet("types")]
        public IActionResult GetBillTypeNames()
        {
            var billTypeNames = Enum.GetNames(typeof(BillType));
            return Ok(billTypeNames);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Bill>>> GetBills()
        {
            return await _context.Bills.ToListAsync();
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutBill(int id, BillUpdateDto billUpdateDto)
        {
            // Controlla se l'ID passato nella route corrisponde a un bill nel database
            var existingBill = await _context.Bills.FindAsync(id);
            if (existingBill == null)
            {
                return NotFound(new { message = $"Bill with ID {id} not found." });
            }

            // Aggiorna solo i campi specificati nel DTO
            if (billUpdateDto.Type.HasValue)
            {
                existingBill.Type = billUpdateDto.Type.Value;
            }

            if (billUpdateDto.Amount.HasValue)
            {
                existingBill.Amount = billUpdateDto.Amount.Value;
            }

            if (billUpdateDto.DueDate.HasValue)
            {
                existingBill.DueDate = billUpdateDto.DueDate.Value;
            }

            if (billUpdateDto.Status.HasValue)
            {
                existingBill.Status = billUpdateDto.Status.Value;
            }

            if (billUpdateDto.PropertyId.HasValue)
            {
                // Controlla se il propertyId associato esiste
                var propertyExists = await _context.Properties.AnyAsync(p => p.Id == billUpdateDto.PropertyId.Value);
                if (!propertyExists)
                {
                    return BadRequest(new { message = $"Property with ID {billUpdateDto.PropertyId.Value} does not exist." });
                }
                existingBill.PropertyId = billUpdateDto.PropertyId.Value;
            }

            // Salva le modifiche
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Failed to update the bill due to a concurrency issue." });
            }

            // Restituisce successo
            return Ok(new { message = "Bill updated successfully.", bill = existingBill });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBill(int id)
        {
            var bill = await _context.Bills.FindAsync(id);
            if (bill == null) return NotFound();
            _context.Bills.Remove(bill);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("OverdueBills/Users")]
        public async Task<ActionResult<IEnumerable<UserBillsDto>>> GetUsersWithOverdueBills()
        {
            var usersWithBills = await (from u in _context.Users
                                        join p in _context.Properties on u.Id equals p.UserId
                                        join b in _context.Bills on p.Id equals b.PropertyId
                                        where u.ReceiveNotificationsExpiredBills
                                              && b.Status == BillStatus.Unpaid
                                              && b.DueDate < DateTime.UtcNow
                                        group new { u, b, p } by new { u.Email, u.FirstName } into g 
                                        select new UserBillsDto
                                        {
                                            Email = g.Key.Email,
                                            FirstName = g.Key.FirstName,
                                            Bills = g.Select(x => new BillDetailsDto
                                            {
                                                BillId = x.b.Id,
                                                Type = x.b.Type.ToString(),
                                                Amount = x.b.Amount,
                                                DueDate = x.b.DueDate,
                                                PropertyName = x.p.Name
                                            }).ToList()
                                        }).ToListAsync();

            return Ok(usersWithBills);
        }
    }
}
