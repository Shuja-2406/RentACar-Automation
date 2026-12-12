using RentACar.Entities.Common;
using RentACar.Entities.Enums;

namespace RentACar.Entities.Models
{
    public class Reservation : BaseEntity
    {
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public int VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = null!;

        public int PickupBranchId { get; set; }
        public Branch PickupBranch { get; set; } = null!;

        public int ReturnBranchId { get; set; }
        public Branch ReturnBranch { get; set; } = null!;

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        public Rental? Rental { get; set; }
    }

    public class Rental : BaseEntity
    {
        public int? ReservationId { get; set; }
        public Reservation? Reservation { get; set; }

        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public int VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public DateTime PickupDate { get; set; }
        public DateTime PlannedReturnDate { get; set; }
        public DateTime? ActualReturnDate { get; set; }

        public int StartKm { get; set; }
        public int? EndKm { get; set; }
        public int FuelOut { get; set; } = 100;
        public int? FuelIn { get; set; }

        public decimal DailyRate { get; set; }
        public decimal ExtrasTotal { get; set; }
        public decimal LateFee { get; set; }
        public decimal TotalAmount { get; set; }

        public RentalStatus Status { get; set; } = RentalStatus.Active;

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public ICollection<RentalExtra> RentalExtras { get; set; } = new List<RentalExtra>();
        public ICollection<DamageReport> DamageReports { get; set; } = new List<DamageReport>();
    }
}
