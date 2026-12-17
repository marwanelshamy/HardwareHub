using System.Globalization;
using System.Text.Json;
using HardwareHub.Models;

namespace HardwareHub.Helpers
{
    // Tiny bilingual helper: the UI language is the request's UI culture ("ar" or "en").
    // Number formatting always stays invariant so prices and model binding never change with language.
    public static class Lang
    {
        public static bool IsAr => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        public static string Code => IsAr ? "ar" : "en";
        public static string Dir => IsAr ? "rtl" : "ltr";

        public static string T(string en, string ar) => IsAr ? ar : en;

        public static string Money(decimal value) =>
            value.ToString("N2", CultureInfo.InvariantCulture) + (IsAr ? " ج.م" : " EGP");

        public static string Name(this Product p) => IsAr ? p.NameAr : p.NameEn;
        public static string? Description(this Product p) => IsAr ? p.DescriptionAr : p.DescriptionEn;
        public static string Name(this Category c) => IsAr ? c.NameAr : c.NameEn;

        public static string StatusText(Models.Enums.OrderStatus s, bool ar) => s switch
        {
            Models.Enums.OrderStatus.Pending => ar ? "قيد المراجعة" : "Pending",
            Models.Enums.OrderStatus.Confirmed => ar ? "تم التأكيد" : "Confirmed",
            Models.Enums.OrderStatus.Shipped => ar ? "تم الشحن" : "Shipped",
            Models.Enums.OrderStatus.Delivered => ar ? "تم التوصيل" : "Delivered",
            Models.Enums.OrderStatus.Cancelled => ar ? "ملغي" : "Cancelled",
            _ => s.ToString()
        };

        public static string StatusText(Models.Enums.OrderStatus s) => StatusText(s, IsAr);

        // Store times are UTC; customers read them in Egypt time
        private static readonly TimeZoneInfo Cairo = FindCairo();
        private static TimeZoneInfo FindCairo()
        {
            foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" })
                if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)) return tz;
            return TimeZoneInfo.Utc;
        }

        public static string LocalTime(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Cairo)
                .ToString("d MMM yyyy, h:mm tt", CultureInfo.GetCultureInfo(IsAr ? "ar-EG" : "en-GB"));
    }

    public static class ProductExtensions
    {
        public static Dictionary<string, string> Specs(this Product p)
        {
            if (string.IsNullOrWhiteSpace(p.SpecsJson)) return new();
            try { return JsonSerializer.Deserialize<Dictionary<string, string>>(p.SpecsJson) ?? new(); }
            catch (JsonException) { return new(); }
        }

        public static string Spec(this Product p, string key) =>
            p.Specs().TryGetValue(key, out var v) ? v : string.Empty;

        // Reference designator like U12 / R3, the part's identity on a schematic
        public static string Designator(this Product p) =>
            (p.Category?.Designator ?? "U") + p.Id;

        // A discount only counts when the old price is above today's price
        public static bool OnSale(this Product p) => p.OldPrice is decimal o && o > p.Price;

        public static int DiscountPercent(this Product p) =>
            p.OnSale() ? (int)Math.Round((1 - p.Price / p.OldPrice!.Value) * 100) : 0;

        // The specs shown on a product card: up to three short values
        public static IEnumerable<string> KeySpecs(this Product p) =>
            p.Specs().Where(kv => !kv.Key.StartsWith('_')).Select(kv => kv.Value).Take(3);
    }
}
