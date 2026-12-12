using System.Text.RegularExpressions;
using RentACar.Entities.Common;

namespace RentACar.Entities.Models
{
    public abstract class Customer : BaseEntity
    {
        private string _email = string.Empty;

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string NationalIdOrPassport { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;

        public string Email
        {
            get => _email;
            set
            {
                if (string.IsNullOrWhiteSpace(value) || !Regex.IsMatch(value.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    throw new ArgumentException("Err_InvalidEmail");
                _email = value.Trim().ToLowerInvariant();
            }
        }

        public DateTime BirthDate { get; set; }
        public string LicenseNumber { get; set; } = string.Empty;
        public DateTime LicenseIssueDate { get; set; }
        public bool IsBlacklisted { get; set; }

        public int Age
        {
            get
            {
                var today = DateTime.Today;
                var age = today.Year - BirthDate.Year;
                if (BirthDate.Date > today.AddYears(-age)) age--;
                return age;
            }
        }

        public int LicenseYears
        {
            get
            {
                var today = DateTime.Today;
                var years = today.Year - LicenseIssueDate.Year;
                if (LicenseIssueDate.Date > today.AddYears(-years)) years--;
                return Math.Max(0, years);
            }
        }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();

        /// <summary>
        /// Polymorphic discount rate: Corporate customers receive a fleet discount.
        /// </summary>
        public abstract decimal GetDiscountRate();

        public virtual string GetDisplayName() => $"{FirstName} {LastName}".Trim();
    }

    public class IndividualCustomer : Customer
    {
        public override decimal GetDiscountRate() => 0m;
    }

    public class CorporateCustomer : Customer
    {
        public string CompanyName { get; set; } = string.Empty;
        public string TaxNumber { get; set; } = string.Empty;

        public override decimal GetDiscountRate() => 0.15m;
        public override string GetDisplayName() => $"{CompanyName} ({FirstName} {LastName})";
    }
}
