using System.Text.Json.Serialization;

namespace BillManagerApi.Models
{
    public enum BillType
    {
        Luce,
        Gas,
        Acqua,
        Tari,
        Bonifica,
        SpeseCondominiali
    }

    public enum BillStatus
    {
        Paid,
        Unpaid
    }

    public class Bill
    {
        public int Id { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public BillType Type { get; set; } // Es. "Luce", "Gas", "Acqua"
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public BillStatus Status { get; set; } = BillStatus.Unpaid;
        public int PropertyId { get; set; } // Chiave esterna che indica a quale casa o proprietá fa riferimento la bolletta
    }
}
