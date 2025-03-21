using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BillManagerApi.Models
{
    // Commento
    [Table("Users")]
    [Index(nameof(Email), IsUnique = true)] // L'attributo definisce un indice unico per l'Email
    public class User
    {
        public int Id { get; set; } // Chiave primaria
        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } // Nome dell'utente
        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } // Cognome dell'utente
        [Required]
        [EmailAddress]
        public string Email { get; set; } // Email unica
        [Required]
        public string PasswordHash { get; set; } // Hash della password
        public bool ReceiveNotificationsExpiredBills { get; set; } = false; // Di default non riceve email
    }
}
