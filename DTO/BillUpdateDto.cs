using BillManagerApi.Models;

namespace BillManagerApi.DTO
{
    public class BillUpdateDto
    {
        public BillType? Type { get; set; } // Campo opzionale
        public decimal? Amount { get; set; } // Campo opzionale
        public DateTime? DueDate { get; set; } // Campo opzionale
        public BillStatus? Status { get; set; } // Campo opzionale
        public int? PropertyId { get; set; } // Campo opzionale
    }
}
