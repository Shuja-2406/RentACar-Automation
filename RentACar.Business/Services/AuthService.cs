using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.DataAccess.Context;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public interface IAuthService
    {
        User? CurrentUser { get; }
        Task<User?> LoginAsync(string username, string password, CancellationToken ct = default);
        void Logout();
        Task<User> CreateUserAsync(string username, string password, string fullName, UserRole role, CancellationToken ct = default);
        Task<List<User>> GetAllUsersAsync(CancellationToken ct = default);
        Task ToggleUserActiveAsync(int userId, CancellationToken ct = default);
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        public User? CurrentUser { get; private set; }

        public AuthService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<User?> LoginAsync(string username, string password, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return null;

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Username == username.Trim() && u.IsActive, ct);

            if (user == null)
                return null;

            byte[] candidateHash = Rfc2898DeriveBytes.Pbkdf2(
                password, user.PasswordSalt, 100_000, HashAlgorithmName.SHA256, 32);

            if (!CryptographicOperations.FixedTimeEquals(candidateHash, user.PasswordHash))
                return null;

            CurrentUser = user;
            return user;
        }

        public void Logout() => CurrentUser = null;

        public async Task<User> CreateUserAsync(string username, string password, string fullName, UserRole role, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                throw new ValidationException("Err_RequiredFields");

            if (await _db.Users.AnyAsync(u => u.Username == username.Trim(), ct))
                throw new BusinessRuleException("Err_DuplicateUsername");

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);

            var user = new User
            {
                Username = username.Trim(),
                PasswordSalt = salt,
                PasswordHash = hash,
                FullName = fullName.Trim(),
                Role = role,
                IsActive = true
            };
            await _db.Users.AddAsync(user, ct);
            await _db.SaveChangesAsync(ct);
            return user;
        }

        public async Task<List<User>> GetAllUsersAsync(CancellationToken ct = default)
            => await _db.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync(ct);

        public async Task ToggleUserActiveAsync(int userId, CancellationToken ct = default)
        {
            var user = await _db.Users.FindAsync(new object[] { userId }, ct)
                ?? throw new NotFoundException("Err_UserNotFound");
            user.IsActive = !user.IsActive;
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }
}
