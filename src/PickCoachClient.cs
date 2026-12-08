using System.Text.Json;
using BuildAdvisor.Data;

namespace BuildAdvisor.Integration;

internal sealed record CoachOffer(string Id, string Name, decimal Score, decimal Support);
internal sealed record CoachAdvice(string Archetype, decimal WinRate, IReadOnlyList<CoachOffer> Offers)
{
    // H2: the nearest community clusters with their similarity (build readiness).
    public IReadOnlyList<ArchetypeCluster> Candidates { get; init; } = [];
}

// What Pick Coach has answered so far. 7.6.1: the "Refresh" button re-scored with the state
// captured before Pick Coach answered (usually "pending"), so the "similar winning decks"
// adjustment shown after its answer vanished on refresh. Take a new snapshot every time.
internal readonly record struct CoachSnapshot(CoachAdvice? Advice, bool Pending)
{
    public static CoachSnapshot Of(Task<CoachAdvice?> task) =>
        new(task.IsCompletedSuccessfully ? task.Result : null, !task.IsCompleted);

    public IReadOnlyDictionary<string, CoachOffer>? Map =>
        Advice?.Offers.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
}

internal sealed class PickCoachClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(6) };
    private static readonly object Gate = new();
    private static readonly Dictionary<string, (DateTimeOffset Until, CoachAdvice? Advice)> Cache = new(StringComparer.Ordinal);
    public async Task<CoachAdvice?> GetAsync(RunContext context, IEnumerable<string> offer, CancellationToken token = default)
    {
        if (NetworkSettings.Offline) return null;
        var offered = offer.ToArray();
        var language = ModLocalization.ApiLanguage;
        var key = ModLocalization.Current + "|" + language + "|" + context.Character + "|" + string.Join(',', context.Cards.OrderBy(x => x)) + "|" + string.Join(',', context.Relics.OrderBy(x => x)) + "|" + string.Join(',', offered.OrderBy(x => x));
        lock (Gate)
        {
            if (Cache.TryGetValue(key, out var cached) && cached.Until > DateTimeOffset.UtcNow) return cached.Advice;
            // Every deck change creates a new key, so expired entries are pruned instead of
            // accumulating for the whole game session.
            if (Cache.Count > 64)
                foreach (var stale in Cache.Where(x => x.Value.Until <= DateTimeOffset.UtcNow).Select(x => x.Key).ToArray()) Cache.Remove(stale);
        }
        var query = $"character={Uri.EscapeDataString(context.Character.ToUpperInvariant())}&cards={Uri.EscapeDataString(string.Join(',', context.Cards))}&relics={Uri.EscapeDataString(string.Join(',', context.Relics))}&offer={Uri.EscapeDataString(string.Join(',', offered))}&lang={language}";
        using var response = await Http.GetAsync("https://spire-codex.com/api/runs/pick-coach?" + query, token);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
        var root = doc.RootElement;
        if (!root.TryGetProperty("available", out var available) || !available.GetBoolean())
        {
            lock (Gate) Cache[key] = (DateTimeOffset.UtcNow.AddMinutes(3), null);
            return null;
        }
        var target = root.TryGetProperty("target", out var targetElement) ? targetElement : default;
        var archetype = Text(target, "name") ?? FallbackArchetypeName();
        var winRate = Number(target, "win_rate") / 100m;
        var offers = root.TryGetProperty("offers", out var rows) && rows.ValueKind == JsonValueKind.Array
            ? rows.EnumerateArray().Select(row => new CoachOffer(Text(row, "id") ?? "?", Text(row, "name") ?? Text(row, "id") ?? "?", Number(row, "coach_score"), Number(row, "winner_support"))).OrderByDescending(x => x.Score).ToArray()
            : [];
        var candidates = root.TryGetProperty("candidates", out var clusters) ? ArchetypeAdvisor.ParseClusters(clusters) : [];
        var result = new CoachAdvice(archetype, winRate, offers) { Candidates = candidates };
        lock (Gate) Cache[key] = (DateTimeOffset.UtcNow.AddMinutes(10), result);
        return result;
    }
    internal static string FallbackArchetypeName(AdvisorLanguage? language = null) =>
        ModLocalization.Translate("смешанный билд", language ?? ModLocalization.Current);

    private static string? Text(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    private static decimal Number(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) && property.TryGetDecimal(out var number) ? number : 0;
}
