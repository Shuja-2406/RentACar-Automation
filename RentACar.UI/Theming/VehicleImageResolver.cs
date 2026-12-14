using System.IO;
using RentACar.Entities.Models;

namespace RentACar.UI.Theming
{
    public static class VehicleImageResolver
    {
        public static Image? Resolve(Vehicle? vehicle)
        {
            if (vehicle == null) return null;

            if (vehicle.Image != null && vehicle.Image.Length > 0)
            {
                using var ms = new MemoryStream(vehicle.Image);
                return new Bitmap(Image.FromStream(ms));
            }

            string modelKey = (vehicle.CarModel?.Name ?? string.Empty).Trim().ToLowerInvariant();
            string modelAsset = modelKey switch
            {
                "clio" => "model_clio.jpg",
                "megane" => "model_megane.jpg",
                "egea" => "model_egea.jpg",
                "500" => "model_500.jpg",
                "corolla" => "model_corolla.jpg",
                "c-hr" => "model_chr.jpg",
                "2008" => "model_2008.jpg",
                "3008" => "model_3008.jpg",
                "320i" => "model_320i.jpg",
                "x5" => "model_x5.jpg",
                "c200" => "model_c200.jpg",
                "vito" => "model_vito.jpg",
                "a4" => "model_audi_a4.jpg",
                "q7" => "model_audi_q7.jpg",
                "civic" => "model_honda_civic.jpg",
                "cr-v" => "model_honda_crv.jpg",
                "golf" => "model_vw_golf.jpg",
                "passat" => "model_vw_passat.jpg",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(modelAsset))
            {
                var exact = DriveNovaTheme.LoadAssetImage(modelAsset);
                if (exact != null) return exact;
            }

            string fallback = (vehicle.Category?.Name ?? string.Empty).ToLowerInvariant() switch
            {
                "economy" => "model_clio.jpg",
                "compact" => "model_corolla.jpg",
                "suv" => "model_2008.jpg",
                "luxury" => "model_320i.jpg",
                "van" => "model_vito.jpg",
                _ => "model_megane.jpg"
            };
            return DriveNovaTheme.LoadAssetImage(fallback);
        }
    }
}
