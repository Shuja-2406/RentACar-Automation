using RentACar.Entities.Models;

namespace RentACar.AI.Services
{
    public sealed record AiAssistantResponse(
        string ReplyText,
        IReadOnlyList<int> RecommendedVehicleIds,
        string ProviderUsed);

    public sealed record FleetSearchFilter(
        string? Category,
        string? Transmission,
        string? FuelType,
        string? City,
        decimal? MaxDailyPrice,
        int? MinSeats,
        string? Keyword,
        string ProviderUsed);

    public sealed record DamageSummaryResult(
        string Summary,
        string Severity,
        decimal SuggestedCost,
        string ProviderUsed);

    public interface IAiService
    {
        string ProviderName { get; }

        Task<AiAssistantResponse> AskAssistantAsync(
            string userMessage,
            IReadOnlyList<Vehicle> availableFleet,
            bool isTurkish,
            CancellationToken ct = default);

        Task<FleetSearchFilter> ParseFleetSearchAsync(
            string naturalQuery,
            CancellationToken ct = default);

        Task<DamageSummaryResult> SummarizeDamageAsync(
            string rawNotes,
            bool isTurkish,
            CancellationToken ct = default);
    }
}
