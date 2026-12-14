using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using RentACar.Entities.Models;

namespace RentACar.UI.Theming
{
    public static class VehicleImageResolver
    {
        private static readonly ConcurrentDictionary<string, Image> ThumbCache = new(StringComparer.OrdinalIgnoreCase);

        public static Image? ResolveCardThumbnail(Vehicle? vehicle, int width = 270, int height = 180)
        {
            if (vehicle == null) return null;

            if (vehicle.Image != null && vehicle.Image.Length > 0)
            {
                using var ms = new MemoryStream(vehicle.Image);
                using var custom = Image.FromStream(ms);
                return FitInsideFrame(custom, width, height);
            }

            string key = $"{vehicle.CarModel?.Name ?? vehicle.Category?.Name ?? "default"}_{width}x{height}";
            return ThumbCache.GetOrAdd(key, _ =>
            {
                var full = Resolve(vehicle);
                return full != null ? FitInsideFrame(full, width, height) : new Bitmap(width, height);
            });
        }

        private static Bitmap FitInsideFrame(Image src, int targetW, int targetH)
        {
            var bmp = new Bitmap(targetW, targetH, PixelFormat.Format32bppPArgb);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.FromArgb(16, 18, 24));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // Exact proportional fit (3:2 source into 3:2 target = edge-to-edge, zero distortion)
            float scale = Math.Min((float)targetW / src.Width, (float)targetH / src.Height);
            int w = Math.Max(1, (int)Math.Round(src.Width * scale));
            int h = Math.Max(1, (int)Math.Round(src.Height * scale));
            int x = (targetW - w) / 2;
            int y = (targetH - h) / 2;
            g.DrawImage(src, x, y, w, h);
            return bmp;
        }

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
                "swift" => "model_suzuki_swift.jpg",
                "vitara" => "model_suzuki_vitara.jpg",
                "egea" => "model_egea.jpg",
                "500" => "model_500.jpg",
                "corolla" => "model_corolla.jpg",
                "c-hr" => "model_chr.jpg",
                "urus" => "model_lambo_urus.jpg",
                "huracan" or "huracán" => "model_lambo_huracan.jpg",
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
                "economy" => "model_suzuki_swift.jpg",
                "compact" => "model_corolla.jpg",
                "suv" => "model_lambo_urus.jpg",
                "luxury" => "model_lambo_huracan.jpg",
                "van" => "model_vito.jpg",
                _ => "model_suzuki_vitara.jpg"
            };
            return DriveNovaTheme.LoadAssetImage(fallback);
        }
    }
}
