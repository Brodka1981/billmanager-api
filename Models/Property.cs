namespace BillManagerApi.Models
{
    public class Property
    {
        public int Id { get; set; } // Chiave primaria
        public string Name { get; set; } // Nome della proprietà, es. "Casa al mare"
        public string Address { get; set; } // Indirizzo, opzionale
    }
}
