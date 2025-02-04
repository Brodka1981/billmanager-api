using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BillManagerApi.Data;
using BillManagerApi.Models;

namespace BillManagerApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PropertiesController : ControllerBase
    {
        private readonly BillContext _context;

        public PropertiesController(BillContext context)
        {
            _context = context;
        }

        // GET: api/Properties/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Property>> GetProperty(int id)
        {
            var property = await _context.Properties.FindAsync(id);

            if (property == null)
            {
                return NotFound();
            }

            return property;
        }

        // Ottieni tutte le bollette per la casa 5 -> GET: api/Properties/5/Bills
        // Filtra per bollette non pagate nella casa3 -> GET: /api/Properties/3/Bills?status=unpaid
        [HttpGet("{id}/Bills")]
        public async Task<ActionResult<IEnumerable<Bill>>> GetPropertyBills(
            int id,
            [FromQuery] BillType? type,
            [FromQuery] BillStatus? status,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var query = _context.Bills.Where(b => b.PropertyId == id);

            if (type.HasValue)
                query = query.Where(b => b.Type == type.Value);

            if (status.HasValue)
                query = query.Where(b => b.Status == status.Value);

            if (startDate.HasValue)
                query = query.Where(b => b.DueDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(b => b.DueDate <= endDate.Value);

            return await query.ToListAsync();
        }

        // Bollette imminenti per la casa 1 -> /api/Properties/1/Bills/Upcoming?endDate=2024-12-31
        [HttpGet("{id}/Bills/Upcoming")]
        public async Task<ActionResult<IEnumerable<Bill>>> GetUpcomingBillsForProperty(int id, [FromQuery] DateTime? endDate)
        {
            var query = _context.Bills
                .Where(b => b.PropertyId == id && b.DueDate >= DateTime.Now && b.Status == BillStatus.Unpaid);

            if (endDate.HasValue)
                query = query.Where(b => b.DueDate <= endDate.Value);

            var bills = await query.ToListAsync();

            if (!bills.Any())
                return NotFound($"No upcoming bills found for property with ID {id}.");

            return bills;
        }

        //Bollette scadute per la casa 2 -> /api/Properties/2/Bills/Overdue
        [HttpGet("{id}/Bills/Overdue")]
        public async Task<ActionResult<IEnumerable<Bill>>> GetOverdueBillsForProperty(int id)
        {
            var overdueBills = await _context.Bills
                .Where(b => b.PropertyId == id && b.DueDate < DateTime.Now && b.Status == BillStatus.Unpaid)
                .ToListAsync();

            if (!overdueBills.Any())
                return NotFound($"No overdue bills found for property with ID {id}.");

            return overdueBills;
        }

    }
}