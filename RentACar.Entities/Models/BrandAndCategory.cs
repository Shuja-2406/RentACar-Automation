using RentACar.Entities.Common;

namespace RentACar.Entities.Models
{
    public class Brand : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public byte[]? LogoImage { get; set; }

        public ICollection<CarModel> Models { get; set; } = new List<CarModel>();
    }

    public class CarModel : BaseEntity
    {
        public int BrandId { get; set; }
        public Brand Brand { get; set; } = null!;
        public string Name { get; set; } = string.Empty;

        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    }

    public class Category : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public decimal BaseDailyRate { get; set; }
        public decimal DepositAmount { get; set; }
        public int MinDriverAge { get; set; } = 21;
        public int MinLicenseYears { get; set; } = 2;

        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    }
}
