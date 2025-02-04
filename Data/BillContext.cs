using Microsoft.EntityFrameworkCore;
using BillManagerApi.Models;

namespace BillManagerApi.Data
{
    public class BillContext : DbContext
    {
        public BillContext(DbContextOptions<BillContext> options) : base(options) { }

        public DbSet<Bill> Bills { get; set; } // Tabella delle bollette
        public DbSet<Property> Properties { get; set; } // Tabella delle proprietà
        public DbSet<User> Users { get; set; } // Tabella degli utenti

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configurazione per salvare l'enum Type come stringa
            modelBuilder.Entity<Bill>()
                .Property(b => b.Type)
                .HasConversion<string>(); // Converte l'enum in stringa nel database

            modelBuilder.Entity<Bill>()
            .Property(b => b.Status)
            .HasConversion<string>(); // Enum Status salvato come stringa

            // Configurazione della relazione tra Bill e Property usando PropertyId
            modelBuilder.Entity<Bill>()
                .HasOne<Property>() // La relazione si basa su PropertyId
                .WithMany() // Una proprietà può avere più bollette
                .HasForeignKey(b => b.PropertyId) // Chiave esterna PropertyId in Bill
                .OnDelete(DeleteBehavior.Cascade); // Imposta il comportamento in caso di eliminazione: se una Property viene eliminata tutte le bollette collegate a quella proprietà saranno eliminate automaticamente.

            // Relazione User-Property
            modelBuilder.Entity<Property>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cancella le proprietà se l'utente è eliminato

            base.OnModelCreating(modelBuilder);
        }
    }
}
