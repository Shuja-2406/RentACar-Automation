using RentACar.Entities.Common;
using RentACar.Entities.Enums;

namespace RentACar.Entities.Models
{
    public class ExtraService : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public decimal PricePerDay { get; set; }

        public ICollection<RentalExtra> RentalExtras { get; set; } = new List<RentalExtra>();
    }

    public class RentalExtra
    {
        public int RentalId { get; set; }
        public Rental Rental { get; set; } = null!;

        public int ExtraServiceId { get; set; }
        public ExtraService ExtraService { get; set; } = null!;

        public int Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
    }

    public class Payment : BaseEntity
    {
        public int RentalId { get; set; }
        public Rental Rental { get; set; } = null!;

        public decimal Amount { get; set; }
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public PaymentMethod Method { get; set; }
        public PaymentType Type { get; set; }
    }

    public class Maintenance : BaseEntity
    {
        public int VehicleId { get; set; }
        public Vehicle Vehicle { get; set; } = null!;

        public string Type { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal Cost { get; set; }
        public int Km { get; set; }
    }

    public class DamageReport : BaseEntity
    {
        public int RentalId { get; set; }
        public Rental Rental { get; set; } = null!;

        public string Description { get; set; } = string.Empty;
        public decimal EstimatedCost { get; set; }
        public byte[]? Photo { get; set; }
        public string? AiSummary { get; set; }
    }
}
