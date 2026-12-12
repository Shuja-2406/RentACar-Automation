using System.Text.RegularExpressions;
using RentACar.Entities.Common;
using RentACar.Entities.Enums;

namespace RentACar.Entities.Models
{
    public class Vehicle : BaseEntity
    {
        private string _plate = string.Empty;
        private decimal _dailyPrice;
        private int _mileage;

        public string Plate
        {
            get => _plate;
            set
            {
                var normalized = (value ?? string.Empty).Replace(" ", string.Empty).ToUpperInvariant();
                if (!Regex.IsMatch(normalized, @"^\d{2}[A-Z]{1,3}\d{2,4}$"))
                    throw new ArgumentException("Err_InvalidPlate");
                _plate = normalized;
            }
        }

        public int CarModelId { get; set; }
        public CarModel CarModel { get; set; } = null!;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public int BranchId { get; set; }
        public Branch Branch { get; set; } = null!;

        public int Year { get; set; }
        public string Color { get; set; } = string.Empty;
        public FuelType FuelType { get; set; }
        public TransmissionType Transmission { get; set; }
        public int Seats { get; set; } = 5;
        public int LuggageCount { get; set; } = 3;
        public bool HasAirConditioning { get; set; } = true;

        public int Mileage
        {
            get => _mileage;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Err_NegativeMileage");
                _mileage = value;
            }
        }

        public decimal DailyPrice
        {
            get => _dailyPrice;
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Err_InvalidDailyPrice");
                _dailyPrice = value;
            }
        }

        public VehicleStatus Status { get; set; } = VehicleStatus.Available;
        public byte[]? Image { get; set; }
        public DateTime InsuranceExpiry { get; set; }
        public DateTime InspectionExpiry { get; set; }

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
        public ICollection<Maintenance> Maintenances { get; set; } = new List<Maintenance>();
    }
}
