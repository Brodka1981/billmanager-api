namespace BillManagerApi.DTO
{
    public class UserBillsDto
    {
        public string Email { get; set; }
        public string FirstName { get; set; }
        public List<BillDetailsDto> Bills { get; set; }
    }

    public class BillDetailsDto
    {
        public int BillId { get; set; }
        public string Type { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string PropertyName { get; set; }
    }
}
