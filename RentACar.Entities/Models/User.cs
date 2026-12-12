using RentACar.Entities.Common;
using RentACar.Entities.Enums;

namespace RentACar.Entities.Models
{
    public class User : BaseEntity
    {
        public string Username { get; set; } = string.Empty;
        public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
        public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Employee;
        public bool IsActive { get; set; } = true;

        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
    }
}
