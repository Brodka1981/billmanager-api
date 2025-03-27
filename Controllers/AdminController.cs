using BillManagerApi.Data;
using BillManagerApi.DTO;
using BillManagerApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BillManagerApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly BillContext _context;
        // Chiave segreta per validare il token JWT
        private const string JwtSecret = "UnaChiaveSegretaMoltoLunga123!";
        private const string AdminKey = "MiaChiaveSuperSegreta"; // Chiave amministrativa
        private const int TokenExpiryMinutes = 120; // Durata del token
        public AdminController(BillContext context)
        {
            _context = context;
        }
        // POST: api/Admin/login
        [HttpPost("login")]
        public async Task<ActionResult<object>> LoginAsync([FromBody] AdminRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null || (!request.Password.Equals(user.PasswordHash)))
            {
                return Unauthorized(new { message = "Chiave di accesso errata." });
            }

            // Genera un token JWT
            var token = GenerateJwtToken(user);

            return Ok(new { token });
        }

        // Metodo per generare un token JWT Generico
        private string GenerateJwtToken()
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(JwtSecret);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[] {
                    new Claim(ClaimTypes.Name, "Admin"),
                    new Claim(ClaimTypes.Role, "Admin"),
                    new Claim(JwtRegisteredClaimNames.Exp, DateTimeOffset.UtcNow.AddMinutes(TokenExpiryMinutes).ToUnixTimeSeconds().ToString())
                }),
                Expires = DateTime.UtcNow.AddMinutes(TokenExpiryMinutes),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        // Metodo per generare un token JWT contenente info sull'utente
        private string GenerateJwtToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(JwtSecret);

            // Aggiungere i claim specifici dell'utente
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // ID utente
                new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"), // Nome completo
                new Claim(ClaimTypes.Email, user.Email), // Email
                new Claim(ClaimTypes.Role, "User"), // Ruolo (esempio)
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(TokenExpiryMinutes),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        // Classe di richiesta per il corpo della richiesta
        public class AdminRequest
        {
            public string Email { get; set; }
            public string Password { get; set; }
        }

        // GET: api/Properties
        [HttpGet("getProperties")]
        public async Task<ActionResult<IEnumerable<Property>>> GetProperties()
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }
            return await _context.Properties.ToListAsync();
        }

        [HttpGet("getPropertiesByUserId/{userId}")]
        public async Task<ActionResult<IEnumerable<Property>>> GetPropertiesByUserId(int userId)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Filtra le proprietà in base all'userId e restituisci la lista
            var properties = await _context.Properties
                                           .Where(p => p.UserId == userId)
                                           .ToListAsync();

            return Ok(properties); // Anche se la lista è vuota, restituisce un array vuoto
        }

        // PUT: api/Properties/5
        [HttpPut("putProperty/{id}")]
        public async Task<IActionResult> PutProperty(int id, Property property)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Controlla che l'ID nella route corrisponda a una proprietà nel database
            var existingProperty = await _context.Properties.FindAsync(id);
            if (existingProperty == null)
            {
                return NotFound(new { message = $"Property with ID {id} not found." });
            }

            // Aggiorna i campi della proprietà esistente
            existingProperty.Name = property.Name;
            existingProperty.Address = property.Address;

            // Salva le modifiche
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Failed to update the property due to a concurrency issue." });
            }

            // Restituisci un successo
            return Ok(new { message = "Property updated successfully.", property = existingProperty });
        }

        // GET: api/Properties/5
        [HttpGet("getPropertyById/{id}")]
        public async Task<ActionResult<Property>> GetProperty(int id)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Ottieni l'ID dell'utente autenticato dai claim del token JWT
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Impossibile determinare l'ID utente." });
            }

            int loggedInUserId = int.Parse(userIdClaim.Value);

            var property = await _context.Properties.FindAsync(id);

            if (property == null)
            {
                return NotFound();
            }

            // Verifica se l'utente autenticato è il proprietario della proprietà
            if (property.UserId != loggedInUserId)
            {
                return Forbid(); // L'utente non ha il permesso di accedere a questa proprietà
            }

            return property;
        }

        [HttpPost("postProperty")]
        public async Task<ActionResult<Property>> PostProperty(Property property)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            _context.Properties.Add(property);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProperty), new { id = property.Id }, property);
        }

        [HttpDelete("deleteProperty/{id}")]
        public async Task<IActionResult> DeleteProperty(int id)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            var property = await _context.Properties.FindAsync(id);
            if (property == null)
            {
                return NotFound();
            }

            // Controlla se ci sono Bills associati a questa proprietà
            var hasBills = await _context.Bills.AnyAsync(b => b.PropertyId == id);
            if (hasBills)
            {
                return BadRequest("The property cannot be deleted because it has associated bills.");
            }

            _context.Properties.Remove(property);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("getBillById/{id}")]
        public async Task<ActionResult<Bill>> GetBill(int id)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Ottieni l'ID dell'utente autenticato dai claim del token JWT
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Impossibile determinare l'ID utente." });
            }

            int loggedInUserId = int.Parse(userIdClaim.Value);

            var bill = await _context.Bills.FindAsync(id);
            if (bill == null) return NotFound();

            var property = await _context.Properties.FindAsync(bill.PropertyId);
            if (property == null)
            {
                return NotFound();
            }

            // Verifica se l'utente autenticato è il proprietario della proprietà
            if (property.UserId != loggedInUserId)
            {
                return Forbid(); // L'utente non ha il permesso di accedere a questa proprietà
            }

            return bill;
        }

        [HttpPost("addBill")]
        public async Task<ActionResult<Bill>> PostBill(Bill bill)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Ottieni l'ID dell'utente autenticato dai claim del token JWT
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Impossibile determinare l'ID utente." });
            }

            int loggedInUserId = int.Parse(userIdClaim.Value);

            var property = await _context.Properties.FindAsync(bill.PropertyId);
            if (property == null)
            {
                return NotFound();
            }

            // Verifica se l'utente autenticato è il proprietario della proprietà
            if (property.UserId != loggedInUserId)
            {
                return Forbid(); // L'utente non ha il permesso di accedere a questa proprietà
            }

            try
            {
                _context.Bills.Add(bill);
                await _context.SaveChangesAsync();
                return CreatedAtAction(nameof(GetBill), new { id = bill.Id }, bill);
            }
            catch (DbUpdateException ex)
            {
                // Gestione dell'errore nel caso di violazione della FK
                return BadRequest("Error while saving the bill: " + ex.Message + " " + ex.InnerException);
            }
        }

        [HttpPost("registerUser")]
        public async Task<ActionResult<User>> RegisterUser([FromBody] User user)
        {
            // Controlla se l'email esiste già
            if (await _context.Users.AnyAsync(u => u.Email == user.Email))
            {
                return Conflict(new { message = "Un utente con questa email esiste già." });
            }

            // Genera un hash per la password
            if (string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                return BadRequest(new { message = "La password è obbligatoria." });
            }

            //user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(user.PasswordHash); // Usa BCrypt per l'hashing delle password

            // Aggiungi l'utente al database
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(getUserByIdPublic), new { id = user.Id }, user);
        }

        [HttpGet("getUserByIdPublic/{id}")]
        public async Task<ActionResult<User>> getUserByIdPublic(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound(new { message = "Utente non trovato." });
            }

            return Ok(user);
        }

        [HttpGet("getAuthenticatedUser")]
        public async Task<ActionResult<User>> GetAuthenticatedUser()
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Ottieni l'ID dell'utente autenticato dai claim del token JWT
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Impossibile determinare l'ID utente." });
            }

            int loggedInUserId = int.Parse(userIdClaim.Value);

            var user = await _context.Users.FindAsync(loggedInUserId);

            if (user == null)
            {
                return NotFound();
            }

            return user;
        }

        [HttpPut("updateReceiveNotifications")]
        public async Task<IActionResult> UpdateReceiveNotifications([FromBody] UpdateNotificationsDto request)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Ottieni l'ID dell'utente autenticato dai claim del token JWT
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Impossibile determinare l'ID utente." });
            }

            int loggedInUserId = int.Parse(userIdClaim.Value);

            // Trova l'utente nel database
            var user = await _context.Users.FindAsync(loggedInUserId);
            if (user == null)
            {
                return NotFound(new { message = "Utente non trovato." });
            }

            // Aggiorna la preferenza di notifica
            user.ReceiveNotificationsExpiredBills = request.ReceiveNotificationsExpiredBills;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Preferenza notifiche aggiornata con successo!" });
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Errore durante l'aggiornamento delle preferenze", error = ex.Message });
            }
        }

        [HttpPut("updateUser")]
        public async Task<IActionResult> updateUser([FromBody] UserUpdateDto request)
        {
            if (!HttpContext.User.Identity.IsAuthenticated)
            {
                return Unauthorized(new { message = "Token non valido o scaduto." });
            }

            // Ottieni l'ID dell'utente autenticato dai claim del token JWT
            var userIdClaim = HttpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Impossibile determinare l'ID utente." });
            }

            int loggedInUserId = int.Parse(userIdClaim.Value);

            // Trova l'utente nel database
            var user = await _context.Users.FindAsync(loggedInUserId);
            if (user == null)
            {
                return NotFound(new { message = "Utente non trovato." });
            }

            if (!string.IsNullOrWhiteSpace(request.FirstName))
            {
                user.FirstName = request.FirstName;
            }
            if (!string.IsNullOrWhiteSpace(request.LastName))
            {
                user.LastName = request.LastName;
            }
            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                user.Email = request.Email;
            }
            if (!string.IsNullOrWhiteSpace(request.PasswordHash))
            {
                user.PasswordHash = request.PasswordHash;
            }

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Preferenza notifiche aggiornata con successo!" });
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Errore durante l'aggiornamento delle preferenze", error = ex.Message });
            }
        }
    }
}
