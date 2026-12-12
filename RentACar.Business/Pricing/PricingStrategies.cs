namespace RentACar.Business.Pricing
{
    public record RentalQuoteRequest(
        decimal DailyPrice,
        DateTime StartDate,
        DateTime EndDate,
        decimal CustomerDiscountRate,
        decimal ExtrasDailyTotal);

    public record RentalQuoteResult(
        string StrategyKey,
        int Days,
        decimal BaseSubtotal,
        decimal StrategyAdjustment,
        decimal CorporateDiscount,
        decimal ExtrasTotal,
        decimal TotalAmount);

    public interface IPricingStrategy
    {
        string StrategyKey { get; }
        RentalQuoteResult Calculate(RentalQuoteRequest request);
    }

    public class StandardPricingStrategy : IPricingStrategy
    {
        public string StrategyKey => "Pricing_Standard";

        public RentalQuoteResult Calculate(RentalQuoteRequest r)
        {
            int days = Math.Max(1, (int)Math.Ceiling((r.EndDate - r.StartDate).TotalDays));
            decimal baseSub = r.DailyPrice * days;
            decimal discount = Math.Round(baseSub * r.CustomerDiscountRate, 2);
            decimal extras = r.ExtrasDailyTotal * days;
            decimal total = Math.Round(baseSub - discount + extras, 2);
            return new RentalQuoteResult(StrategyKey, days, baseSub, 0m, discount, extras, total);
        }
    }

    public class WeekendPricingStrategy : IPricingStrategy
    {
        public string StrategyKey => "Pricing_Weekend";

        public RentalQuoteResult Calculate(RentalQuoteRequest r)
        {
            int days = Math.Max(1, (int)Math.Ceiling((r.EndDate - r.StartDate).TotalDays));
            decimal baseSub = r.DailyPrice * days;
            decimal surcharge = Math.Round(baseSub * 0.15m, 2); // +15% weekend demand
            decimal afterAdj = baseSub + surcharge;
            decimal discount = Math.Round(afterAdj * r.CustomerDiscountRate, 2);
            decimal extras = r.ExtrasDailyTotal * days;
            decimal total = Math.Round(afterAdj - discount + extras, 2);
            return new RentalQuoteResult(StrategyKey, days, baseSub, surcharge, discount, extras, total);
        }
    }

    public class LongTermPricingStrategy : IPricingStrategy
    {
        public string StrategyKey => "Pricing_LongTerm";

        public RentalQuoteResult Calculate(RentalQuoteRequest r)
        {
            int days = Math.Max(1, (int)Math.Ceiling((r.EndDate - r.StartDate).TotalDays));
            decimal baseSub = r.DailyPrice * days;
            decimal longTermDiscount = -Math.Round(baseSub * 0.15m, 2); // -15% for 7+ days
            decimal afterAdj = baseSub + longTermDiscount;
            decimal corpDiscount = Math.Round(afterAdj * r.CustomerDiscountRate, 2);
            decimal extras = r.ExtrasDailyTotal * days;
            decimal total = Math.Round(afterAdj - corpDiscount + extras, 2);
            return new RentalQuoteResult(StrategyKey, days, baseSub, longTermDiscount, corpDiscount, extras, total);
        }
    }

    public class PricingStrategyFactory
    {
        private readonly Dictionary<string, IPricingStrategy> _strategies;

        public PricingStrategyFactory()
        {
            _strategies = new Dictionary<string, IPricingStrategy>
            {
                ["standard"] = new StandardPricingStrategy(),
                ["weekend"] = new WeekendPricingStrategy(),
                ["longterm"] = new LongTermPricingStrategy()
            };
        }

        public IPricingStrategy GetStrategy(DateTime start, DateTime end)
        {
            int days = Math.Max(1, (int)Math.Ceiling((end - start).TotalDays));
            if (days >= 7)
                return _strategies["longterm"];

            bool includesWeekend = Enumerable.Range(0, days)
                .Select(d => start.Date.AddDays(d).DayOfWeek)
                .Any(dw => dw == DayOfWeek.Friday || dw == DayOfWeek.Saturday || dw == DayOfWeek.Sunday);

            return includesWeekend ? _strategies["weekend"] : _strategies["standard"];
        }
    }
}
