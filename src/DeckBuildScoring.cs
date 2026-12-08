using BuildAdvisor.Data;

namespace BuildAdvisor.Integration;

internal sealed record ScoreAdjustment(decimal Value, string Label);
internal sealed record OfferScore(string Id, string Name, decimal Final, decimal Community, decimal Context, string Role, string Reason,
    decimal Confidence = 0m, decimal Personal = 0m, string Impact = "", string TagText = "",
    IReadOnlyList<ScoreAdjustment>? Adjustments = null, decimal? CommunityLift = null, int LiftSamples = 0,
    IReadOnlyList<ScoreAdjustment>? RawAdjustments = null)
{
    // 7.3.1: set for card rewards; TakeSkipModel.WinDelta is measured against it.
    public TakeSkipFrame? Frame { get; init; }
}
internal sealed record BuildAssessment(string Summary, IReadOnlyList<string> Needs, IReadOnlyList<string> Archetypes, decimal AverageCost, int SkipScore, IReadOnlyList<OfferScore> Offers);

// The Regent's Colorless route is a creation engine, not a blanket bonus to every gray card.
// Current game text and the 35,631-run prior distinguish payoffs, generators and cards that
// dispose of weak random creations. This prevents a generator without an engine from looking
// like a complete build by itself.
internal static class RegentColorlessArchetype
{
    private static readonly HashSet<string> Payoffs = new(StringComparer.OrdinalIgnoreCase)
        { "ARSENAL", "PILLAR_OF_CREATION", "SUPERMASSIVE" };
    private static readonly HashSet<string> Generators = new(StringComparer.OrdinalIgnoreCase)
        { "MANIFEST_AUTHORITY", "BUNDLE_OF_JOY", "QUASAR", "SPECTRUM_SHIFT", "JACK_OF_ALL_TRADES", "HEIRLOOM_HAMMER" };
    private static readonly HashSet<string> Supports = new(StringComparer.OrdinalIgnoreCase)
        { "BEGONE", "TYRANNY", "CHARGE", "GUARDS", "HEIRLOOM_HAMMER" };

    private static string Key(CardDefinition card) => SpireCodexMetricsClient.NormalizeId(card.Id);
    public static bool IsPayoff(CardDefinition card) => Payoffs.Contains(Key(card));
    public static bool IsGenerator(CardDefinition card)
    {
        if (Generators.Contains(Key(card))) return true;
        var text = (card.Id + " " + card.Description).ToUpperInvariant();
        return Has(text, "RANDOM COLORLESS", "БЕСЦВЕТН", "随机无色") && Has(text, "ADD", "CREATE", "ДОБАВ", "СОЗДА", "加入", "添加", "生成");
    }
    public static bool IsSupport(CardDefinition card) => Supports.Contains(Key(card));
    public static bool IsMatch(CardDefinition card) => IsPayoff(card) || IsGenerator(card) || IsSupport(card);
    public static decimal Bonus(CardDefinition card, IReadOnlyList<CardDefinition> deck)
    {
        var payoffCount = deck.Count(IsPayoff);
        var generatorCount = deck.Count(IsGenerator);
        if (IsPayoff(card)) return generatorCount > 0 ? 18m : 10m;
        if (IsGenerator(card)) return payoffCount > 0 ? 16m : 5m;
        if (IsSupport(card)) return generatorCount > 0 ? 9m : 3m;
        return 0m;
    }
    private static bool Has(string text, params string[] tokens) => tokens.Any(text.Contains);
}

// Relic roles taken from the game assembly (Slay the Spire 2 v0.111): relics that override
// ModifyMaxEnergy, ModifyHpLost and ModifyMerchantPrice. The 6.16 substring lists (COFFEE,
// CROWN, FUSION, KEY…) were Slay the Spire 1 names and matched no relic in this game.
internal static class RelicKnowledge
{
    private static readonly HashSet<string> MaxEnergy = new(StringComparer.Ordinal)
    {
        "BLESSEDANTLER", "BLOODSOAKEDROSE", "BREAD", "ECTOPLASM", "PAELSFLESH", "PHILOSOPHERSSTONE",
        "PRISMATICGEM", "PUMPKINCANDLE", "SOZU", "SPIKEDGAUNTLETS", "VELVETCHOKER", "WHISPERINGEARRING"
    };
    private static readonly HashSet<string> Survival = new(StringComparer.Ordinal)
    {
        "TUNGSTENROD", "ORICHALCUM", "FAKEORICHALCUM", "BEATINGREMNANT", "THEBOOT"
    };
    private static readonly HashSet<string> Economy = new(StringComparer.Ordinal) { "MEMBERSHIPCARD", "THECOURIER" };

    // Game IDs are snake case (PAELS_FLESH) while class names are Pascal case (PaelsFlesh);
    // comparing letters and digits only accepts both spellings.
    private static string Compact(string id) => new string(id.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
    public static bool GivesEnergy(string id) => MaxEnergy.Contains(Compact(id));
    public static bool HelpsSurvival(string id) => Survival.Contains(Compact(id));
    public static bool HelpsEconomy(string id) => Economy.Contains(Compact(id));
}

internal static class ScoreExplanation
{
    // M4 (StsCompanion shows a five-factor breakdown on hover): adjustments grouped by meaning,
    // each group summed, then the result on the 0-100 scale and on the win-rate scale.
    internal static readonly (string Group, string[] Labels)[] Groups =
    [
        ("Потребности колоды", ["нужна защита", "быстрый урон", "нужен добор", "даёт энергию", "дорогая при нехватке энергии", "сложность разыгрывания", "усиление к поздней игре", "выживаемость", "экономика"]),
        ("Архетип и синергия", ["синергия с реликвией", "синергия архетипа", "не подходит выбранному архетипу", "ограничение другого архетипа", "похожие победные колоды", "ключевая карта архетипа"]),
        ("Копии и размер колоды", ["копия", "размер колоды", "несколько структурных минусов"]),
        ("Акт и босс", ["ценность в акте", "подготовка к боссу"]),
        ("Команда", ["защита напарника", "усиление напарника", "атаки напарников", "архетип напарника"]),
        ("Улучшение", ["улучшенная версия"]),
        ("Личное и похожие ситуации", ["ваша поправка", "ваша история выборов", "похожие ситуации"]),
    ];

    internal static string GroupOf(string label) =>
        Groups.FirstOrDefault(g => g.Labels.Any(prefix => label.StartsWith(prefix, StringComparison.Ordinal))).Group ?? "Прочее";

    public static string Breakdown(OfferScore score)
    {
        var baseline = (int)Math.Round(score.Community, MidpointRounding.AwayFromZero);
        var target = (int)Math.Round(score.Final, MidpointRounding.AwayFromZero);
        var groups = (score.Adjustments ?? []).Where(x => x.Label != "граница шкалы")
            .GroupBy(x => GroupOf(x.Label))
            .Select(g => (Group: g.Key, Value: g.Sum(x => x.Value), Detail: string.Join(", ", g.Select(x => x.Label).Distinct())))
            .Where(x => Math.Abs(x.Value) >= .5m)
            .OrderBy(x => Array.FindIndex(Groups, g => g.Group == x.Group) is var index && index < 0 ? 99 : index)
            .ToList();
        var lines = new List<string> { $"База (статистика сообщества): {baseline}" };
        lines.AddRange(groups.Select(x => $"{x.Group}: {(int)Math.Round(x.Value, MidpointRounding.AwayFromZero):+#;-#;0} ({x.Detail})"));
        var shown = baseline + groups.Sum(x => (int)Math.Round(x.Value, MidpointRounding.AwayFromZero));
        if (shown != target) lines.Add($"Граница шкалы и округление: {target - shown:+#;-#;0}");
        lines.Add($"Итог: {target}/100 · {TakeSkipModel.Format(TakeSkipModel.WinDelta(score))} п.п. к порогу взятия · уверенность {TakeSkipModel.Evidence(score)}");
        if (score.Frame is { } frame) lines.Add($"Порог взятия: середина статистики {TakeSkipModel.Format(frame.Center)} п.п. лифта и поправка {TakeSkipModel.Format(frame.Bar)} п.п. на акт, размер колоды и частоту пропусков; у этой карты {TakeSkipModel.Format(TakeSkipModel.RawWinDelta(score))} п.п. с поправками колоды.");
        if (score.CommunityLift is { } lift) lines.Add($"Лифт сообщества: {TakeSkipModel.Format(lift)} п.п. по {score.LiftSamples} выборам");
        return string.Join("\n", lines);
    }

    public static string Formula(OfferScore score)
    {
        var baseline = (int)Math.Round(score.Community, MidpointRounding.AwayFromZero);
        var target = (int)Math.Round(score.Final, MidpointRounding.AwayFromZero);
        var parts = (score.Adjustments ?? []).Where(x => Math.Abs(x.Value) >= .05m)
            .Select(x => (Value: (int)Math.Round(x.Value, MidpointRounding.AwayFromZero), x.Label))
            .Where(x => x.Value != 0).ToList();
        var missing = target - baseline - parts.Sum(x => x.Value);
        if (missing != 0 && parts.Count > 0)
        {
            var index = Enumerable.Range(0, parts.Count).OrderByDescending(i => Math.Abs(parts[i].Value)).First();
            parts[index] = (parts[index].Value + missing, parts[index].Label);
        }
        else if (missing != 0) parts.Add((missing, "поправка текущей колоды"));

        var changes = string.Join(" ", parts.Where(x => x.Value != 0)
            .Select(x => $"{x.Value:+#;-#;0} ({x.Label})"));
        return changes.Length == 0 ? $"База {baseline} = {target}/100" : $"База {baseline} {changes} = {target}/100";
    }
}

// The official Bayesian Codex Score is the quality baseline. Elo is a deliberately bounded
// preference signal; deck needs, archetype, duplicates and floor remain a separate local layer.
internal static class DeckBuildScoring
{
    public static BuildAssessment Evaluate(RunContext context, IEnumerable<string> offerIds,
        IReadOnlyDictionary<string, CardDefinition> cards, IReadOnlyDictionary<string, EntityMetric> metrics,
        IReadOnlyDictionary<string, CoachOffer>? coach = null, IReadOnlySet<string>? upgradedOffers = null, ArchetypeDirection? direction = null)
    {
        CardDefinition? Find(string id) => cards.TryGetValue(SpireCodexMetricsClient.NormalizeId(id), out var card) ? card : null;
        // M5: CardStates is read from the same deck objects as Cards and in the same order, so an
        // upgraded instance is scored with its upgraded numbers (cost, damage, block, draw).
        var upgradedDeck = context.CardStates.Count == context.Cards.Count;
        var deck = context.Cards.Select((id, index) =>
                Find(id) is { } card && upgradedDeck && context.CardStates[index].UpgradeLevel > 0 ? CardUpgrades.Upgraded(card) : Find(id))
            .Where(x => x is not null).Cast<CardDefinition>().ToArray();
        var averageCost = deck.Where(x => x.Cost >= 0).Select(x => x.Cost).DefaultIfEmpty(0).Average();
        var defense = deck.Count(x => x.Block > 0);
        var attacks = deck.Count(x => x.Type.Contains("attack", StringComparison.OrdinalIgnoreCase));
        var powers = deck.Count(x => x.Type.Contains("power", StringComparison.OrdinalIgnoreCase));
        var draw = deck.Sum(x => Math.Max(0, x.Draw));
        var energy = deck.Sum(x => Math.Max(0, x.Energy));
        var detectedArchetypes = DetectArchetypes(context.Character, deck, context.Floor);
        var archetypes = ArchetypePreferences.Apply(context.Character, detectedArchetypes);
        var threat = EncounterThreatModel.Assess(context);
        // H5: the other players of a co-op run (none in single player).
        var team = context.Teammates.Select(mate => TeamAdvisor.Profile(mate, cards, context.Act, context.Floor)).ToArray();
        // Starter Strike/Defend copies are counted in the summary but do not satisfy a need:
        // five Strikes are not "enough damage" for Act 1 elites and four Defends are not a
        // defensive plan. Only reward-quality cards count as coverage.
        var core = deck.Where(x => !CardTaxonomy.IsStarterStrikeOrDefend(x)).ToArray();
        var coreDefense = core.Count(x => x.Block > 0);
        var coreAttacks = core.Count(x => x.Damage > 0 && x.Type.Contains("attack", StringComparison.OrdinalIgnoreCase));
        var defenseTarget = context.Act switch { <= 1 => context.Floor >= 8 ? 1 : 0, 2 => 2, _ => 3 };
        var needs = new List<string>();
        if (context.Hp > 0 && context.Hp * 3 < context.MaxHp || coreDefense < defenseTarget) needs.Add("защита");
        if (context.Act == 1 && coreAttacks < 2) needs.Add("быстрый урон");
        if (context.Act >= 2 && powers < 2 && !archetypes.Any(x => x.Contains("Темп"))) needs.Add("масштабирование");
        // 7.6: no draw need in act 1. On 174k v0.111.x runs a draw card picked in act 1 won no more
        // than its community lift predicts (floors 1-8: -0.4/-0.3/+0.1 pp on train/validation/test),
        // and where the bonus moved a draw card above the community favourite it chose a card with
        // about 1 pp less lift that did not win more. Starter decks reach 14 cards after 2-4 rewards,
        // so the bonus used to push weak draw cards early.
        if (context.Act >= 2 && deck.Length >= 14 && draw < 2) needs.Add("добор");
        if (averageCost >= 1.7 && energy == 0 && !context.Relics.Any(IsEnergyRelic)) needs.Add("энергия");
        if (needs.Count == 0) needs.Add("синергия/качество");

        var offered = offerIds.Distinct().ToArray();
        var choiceSignals = offered.Select(id =>
        {
            var key = SpireCodexMetricsClient.NormalizeId(id);
            var copies = deck.Count(x => SpireCodexMetricsClient.NormalizeId(x.Id) == key);
            return RunHistoryInsights.ChoiceSignal(context.Character, id, context.Act, deck.Length, copies);
        }).ToArray();
        var choiceAdjustments = CenteredChoiceAdjustments(choiceSignals);
        var coachCentre = CoachCentre(offered, coach);
        var offers = offered.Select((id, index) => Score(id, Find(id), context, deck, metrics, coach, needs, archetypes, threat, averageCost, choiceAdjustments[index],
            upgradedOffers?.Contains(SpireCodexMetricsClient.NormalizeId(id)) == true, direction, team, coachCentre)).OrderByDescending(x => x.Final).ToArray();
        var best = offers.FirstOrDefault()?.Final ?? 0;
        var missesCurrentNeed = !needs.SequenceEqual(["синергия/качество"]) && offers.All(x => x.Context <= 0);
        var heuristicSkip = Math.Clamp(20
            + Math.Clamp((deck.Length - 12) * 3, 0, 30)
            + (needs.SequenceEqual(["синергия/качество"]) ? 15 : 0)
            + (missesCurrentNeed ? 25 : 0)
            + (best < 55 ? 20 : best < 65 ? 10 : 0)
            - (best >= 80 ? 25 : best >= 70 ? 12 : 0), 0, 100);
        // The corpus model estimates whether players took no card in a comparable state.
        // Its deployment threshold was selected on validation only; the old rule remains a
        // deterministic fallback for installations with missing or incompatible model data.
        var learnedSkip = RunHistoryInsights.SkipProbability(context, offered, choiceSignals);
        var skip = learnedSkip is { } probability
            ? Math.Clamp((int)Math.Round(probability * 100m, MidpointRounding.AwayFromZero), 0, 100)
            : heuristicSkip;
        var selected = ArchetypePreferences.Get(context.Character);
        var archetypeText = archetypes.Count == 0 ? "архетип ещё не определён" : string.Join(" + ", archetypes) + (selected == "Авто" ? " (авто)" : " (выбран вручную)");
        var segmentRisk = SegmentRiskModel.Assess(context);
        var summary = $"Колода: {deck.Length} карт · ср. стоимость {averageCost:0.0} · атаки {attacks} · защита {defense} · добор {draw} · энергия {energy}.\n" +
                      $"Направление: {archetypeText}. Сейчас важнее: {string.Join(", ", needs)}.\n" + EncounterThreatModel.Summary(threat);
        if (segmentRisk.IsAvailable) summary += "\n" + SegmentRiskModel.Summary(segmentRisk);
        if (team.Length > 0) summary += "\n" + TeamAdvisor.Summary(team);
        var frame = TakeSkipCalibration.Frame(context, deck.Length, skip, metrics, cards);
        offers = offers.Select(x => x with { Frame = frame }).ToArray();
        return new BuildAssessment(summary, needs, archetypes, (decimal)averageCost, skip, offers);
    }

    // 7.6.1: Pick Coach gives almost every offered card a positive score (mean about 8 of 12), so an
    // absolute bonus lifted all cards over the take threshold, which was fitted on replays without
    // Pick Coach: on 872 runs submitted after Spire Codex's daily dump, advised skips fell from
    // 22 / 32 / 43 % to 12 / 21 / 33 % per act once Pick Coach answered. Only the difference between
    // the offered cards is kept, as for the learned choice adjustment. Outcome check on the same runs
    // (runs in the dump are excluded: Pick Coach counts a winning run among its own "nearby winning
    // decks"): +1 coach point on the taken card relative to the offer = +0.24 pp of win rate
    // (95 % CI −0.19..+0.75); the bonus is worth about +0.16 pp per point, so its size is kept.
    internal static decimal CoachCentre(IEnumerable<string> offered, IReadOnlyDictionary<string, CoachOffer>? coach)
    {
        if (coach is null) return 0m;
        var scores = offered.Select(id => coach.TryGetValue(SpireCodexMetricsClient.NormalizeId(id), out var offer) ? Math.Clamp(offer.Score, -12m, 12m) : 0m).ToArray();
        return scores.Length == 0 ? 0m : scores.Average();
    }

    private static OfferScore Score(string id, CardDefinition? card, RunContext context, IReadOnlyList<CardDefinition> deck,
        IReadOnlyDictionary<string, EntityMetric> metrics, IReadOnlyDictionary<string, CoachOffer>? coach,
        IReadOnlyList<string> needs, IReadOnlyList<string> archetypes, ThreatAssessment threat, double averageCost, decimal learnedChoiceAdjustment,
        bool upgraded = false, ArchetypeDirection? direction = null, IReadOnlyList<TeammateProfile>? team = null, decimal coachCentre = 0m)
    {
        var key = SpireCodexMetricsClient.NormalizeId(id);
        var name = (card?.Name ?? (metrics.TryGetValue(key, out var itemName) ? itemName.Name : id)) + (upgraded ? "+" : "");
        // Community metrics describe the base card (rewards are usually offered unupgraded); the
        // upgraded offer is scored with its real numbers plus the value of the upgrade itself.
        var upgradeValue = upgraded && card is not null ? CardUpgrades.Value(card) : 0m;
        if (upgraded && card is not null) card = CardUpgrades.Upgraded(card);
        var hasMetric = metrics.TryGetValue(key, out var metric);
        var confidence = hasMetric ? Math.Clamp((decimal)Math.Sqrt(Math.Clamp(metric!.Samples, 0, 1000) / 1000d), 0m, 1m) : 0m;
        var fallback = hasMetric ? Math.Clamp(50m + (metric!.WinRate - .5m) * 100m, 0m, 100m) : 50m;
        // Codex Score already contains Bayesian shrinkage. Only the legacy fallback needs local
        // shrinkage; applying it twice would incorrectly flatten the official S-D scale.
        var community = metric?.CodexScore is { }
            ? CalibratedCommunity(metric, metrics)
            : 50m + (fallback - 50m) * confidence;
        var contextScore = 0m; var notes = new List<string>(); var adjustments = new List<ScoreAdjustment>(); var raw = new List<ScoreAdjustment>();
        void Adjust(decimal value, string label, string? detail = null)
        {
            // H3: the hand value times its corpus-fitted weight; the raw value feeds calibration.
            raw.Add(new ScoreAdjustment(value, label));
            value *= ScoreWeights.For(label);
            if (value == 0m) return;
            contextScore += value;
            adjustments.Add(new ScoreAdjustment(value, label));
            notes.Add($"{value:+#.#;-#.#;0} {detail ?? label}");
        }
        if (card is null) { notes.Add("модель карты не найдена"); return new OfferScore(id, name, community, community, 0, "неизвестно", string.Join(", ", notes), confidence, CommunityLift: metric?.Lift, LiftSamples: metric?.LiftSamples ?? 0); }
        var role = Role(card);
        if (upgradeValue > 0) Adjust(upgradeValue, "улучшенная версия");
        var userTier = TierOverrides.ForCard(context.Character, id);
        if (userTier != 0) Adjust(userTier, "ваша поправка", $"ваша поправка из tier-overrides.json ({userTier:+0;-0})");
        // 7.4: relic × card synergies that held on held-out corpus runs (RelicSynergies).
        foreach (var (points, text) in RelicSynergies.For(card, context.Relics)) Adjust(points, "синергия с реликвией", text);
        if (needs.Contains("защита") && card.Block > 0) Adjust(25, "нужна защита", $"закрывает дефицит защиты ({card.Block} блока)");
        if (needs.Contains("быстрый урон") && card.Damage > 0 && card.Cost <= 2) Adjust(15, "быстрый урон");
        var selectedArchetype = ArchetypePreferences.Get(context.Character);
        var manualArchetype = selectedArchetype != "Авто";
        var cardText = (card.Id + " " + card.Description).ToUpperInvariant();
        var matchesSelected = manualArchetype && MatchesArchetype(cardText, card, selectedArchetype);
        var competing = manualArchetype && !matchesSelected
            ? CompetingArchetypes(context.Character, selectedArchetype).Where(x => MatchesArchetype(cardText, card, x) && !CompatibleArchetypes(selectedArchetype, x)).ToArray()
            : [];
        var scalingCandidate = card.Type.Contains("power", StringComparison.OrdinalIgnoreCase) || Has(card, "strength", "dexterity", "focus", "ритуал", "сила", "ловкость");
        if (needs.Contains("масштабирование") && scalingCandidate && competing.Length == 0) Adjust(18, "усиление к поздней игре");
        if (needs.Contains("добор") && card.Draw > 0) Adjust(16, "нужен добор", $"добор ({card.Draw})");
        if (needs.Contains("энергия") && card.Energy > 0) Adjust(28, "даёт энергию", $"энергия ({card.Energy})");
        if (needs.Contains("энергия") && card.Cost >= 2 && card.Energy == 0) Adjust(-16, "дорогая при нехватке энергии");
        if (card.Cost >= 3 && averageCost >= 1.7 && card.Energy == 0) Adjust(-8, "сложность разыгрывания");
        var threatBonus = EncounterThreatModel.Adjustment(card, threat);
        if (threatBonus != 0) Adjust(threatBonus, "подготовка к боссу");
        var archetypeBonus = ArchetypeBonus(card, archetypes, deck);
        if (archetypeBonus != 0) Adjust(archetypeBonus, "синергия архетипа");
        if (team is { Count: > 0 })
            foreach (var (value, label) in TeamAdvisor.Adjust(card, context.Character, archetypes, team, archetype => MatchesArchetype(cardText, card, archetype)))
                Adjust(value, label);
        var conflictPenalty = competing.Length == 0 ? 0m : context.Act switch { 1 => -22m, 2 => -30m, _ => -38m };
        if (conflictPenalty != 0)
        {
            Adjust(conflictPenalty, "не подходит выбранному архетипу", $"конфликт с ручным архетипом {selectedArchetype} ({string.Join("/", competing)})");
        }
        // Pick Coach reports commitment delta/support, not a replacement 0-100 card score.
        // Treat it as bounded contextual evidence on top of community quality.
        // 7.6.1: relative to the other offered cards (CoachCentre). A card Pick Coach does not list
        // has no support among nearby winning decks (score 0).
        if (coach is not null)
        {
            var suggested = coach.TryGetValue(key, out var offer) ? Math.Clamp(offer.Score, -12m, 12m) : 0m;
            var coachBonus = suggested - coachCentre;
            // Similar winning decks must not silently override an explicit player direction.
            if (competing.Length > 0) coachBonus = Math.Min(0m, coachBonus);
            if (coachBonus != 0m) Adjust(coachBonus, "похожие победные колоды");
        }
        // H2: a missing defining card of the community archetype the deck is building towards.
        var keyCard = competing.Length > 0 ? 0m : ArchetypeAdvisor.Bonus(direction, id, context.Cards);
        if (keyCard != 0) Adjust(keyCard, "ключевая карта архетипа", $"ключевая карта архетипа {direction!.Name}");
        var personal = PersonalRunDiary.PreferenceBonus(context.Character, id);
        if (personal != 0) Adjust(personal, "ваша история выборов");
        var copies = deck.Count(x => SpireCodexMetricsClient.NormalizeId(x.Id) == key);
        var fillsNeed = needs.Any(need => Addresses(card, need));
        var effectiveFillsNeed = fillsNeed && competing.Length == 0;
        var repeatable = CardSemanticTags.IsNaturallyRepeatable(card);
        var duplicateAdjustment = RunHistoryInsights.DuplicateAdjustment(context.Character, id, copies + 1, repeatable, effectiveFillsNeed, context.Act);
        if (duplicateAdjustment != 0)
        {
            var evidence = RunHistoryInsights.ForCard(context.Character, id);
            var source = RunHistoryInsights.HasReliableDuplicateEvidence(evidence) ? "с учётом истории забегов" : "по структуре колоды";
            Adjust(duplicateAdjustment, $"копия {copies + 1}", $"копия {copies + 1} ({source})");
        }
        var sizeAdjustment = RunHistoryInsights.DeckSizeAdjustment(context, deck.Count + 1);
        // Even a synergistic card consumes a draw in an oversized late-game deck. Direct need
        // and archetype fit reduce the slot tax, but no longer erase it completely.
        if (effectiveFillsNeed) sizeAdjustment *= .65m;
        if (sizeAdjustment != 0)
        {
            Adjust(sizeAdjustment, "размер колоды", $"размер колоды (ориентир {RunHistoryInsights.ExpectedDeckSize(context.Character, context.Floor)})");
        }
        var stageAdjustment = StageAdjustment(card, context, effectiveFillsNeed, archetypeBonus > 0, competing.Length > 0, deck.Count);
        if (stageAdjustment != 0)
        {
            Adjust(stageAdjustment, $"ценность в акте {context.Act}");
        }
        var structuralPenalties = new[] { duplicateAdjustment, sizeAdjustment, stageAdjustment }.Where(x => x < 0m).ToArray();
        if (structuralPenalties.Length >= 2)
        {
            // Multiple independent forms of bloat compound each other: an extra late-game copy
            // in an oversized deck is worse than either warning in isolation.
            var multiplier = context.Act switch { 1 => .25m, 2 => .40m, _ => .60m };
            var compoundPenalty = -Math.Min(18m, Math.Abs(structuralPenalties.Sum()) * multiplier);
            Adjust(compoundPenalty, "несколько структурных минусов", "дубликат, размер колоды и поздняя ценность усиливают друг друга");
        }
        if (notes.Count == 0) notes.Add("нейтральна к текущим потребностям");
        // Positive evidence has diminishing returns near the top of the scale. This prevents
        // a globally strong card plus two correlated bonuses from turning into an automatic 100.
        // Penalties remain linear because a conflict or an unnecessary slot is real downside.
        var contextual = contextScore > 0m
            ? contextScore * Math.Max(0m, 100m - community) / 70m
            : contextScore;
        var finalBeforeLimits = Math.Clamp(community + contextual, 0m, 100m);
        var final = finalBeforeLimits;
        var appliedFactor = contextScore > 0m && contextScore != 0m ? contextual / contextScore : 1m;
        var appliedAdjustments = adjustments.Select(x => new ScoreAdjustment(x.Value * appliedFactor, x.Label)).ToList();
        var clampDifference = finalBeforeLimits - (community + contextual);
        if (Math.Abs(clampDifference) >= .05m) appliedAdjustments.Add(new ScoreAdjustment(clampDifference, "граница шкалы"));
        if (learnedChoiceAdjustment != 0m)
        {
            raw.Add(new ScoreAdjustment(learnedChoiceAdjustment, "похожие ситуации"));
            var beforeLearned = final;
            final = Math.Clamp(final + learnedChoiceAdjustment * ScoreWeights.For("похожие ситуации"), 0m, 100m);
            var applied = final - beforeLearned;
            if (Math.Abs(applied) >= .05m)
            {
                appliedAdjustments.Add(new ScoreAdjustment(applied, "похожие ситуации"));
                notes.Add($"{applied:+#.#;-#.#;0} выборы в похожих колодах");
            }
        }
        if (competing.Length > 0)
        {
            var ceiling = context.Act switch { 1 => 67m, 2 => 59m, _ => 49m } + (effectiveFillsNeed ? 8m : 0m);
            if (final > ceiling)
            {
                appliedAdjustments.Add(new ScoreAdjustment(ceiling - final, "ограничение другого архетипа"));
                final = ceiling;
                notes.Add($"предел {ceiling:F0}: карта другого архетипа");
            }
        }
        var impact = Impact(card, deck, needs, averageCost);
        var tagText = CardSemanticTags.Describe(card, context, final, contextScore, deck, archetypes);
        return new OfferScore(id, name, final, community, contextScore, role, string.Join("; ", notes), confidence, personal, impact, tagText, appliedAdjustments, metric?.Lift, metric?.LiftSamples ?? 0, raw);
    }

    internal static decimal[] CenteredChoiceAdjustments(IReadOnlyList<decimal?> signals)
    {
        if (signals.Count == 0 || signals.All(x => x is null)) return new decimal[signals.Count];
        const decimal neutral = .24m;
        var values = signals.Select(x => x ?? neutral).ToArray();
        var average = values.Average();
        return values.Select(x => Math.Clamp((x - average) * 100m, -10m, 10m)).ToArray();
    }

    private static decimal EloAdjustment(EntityMetric metric)
    {
        if (metric.Elo is not { } elo || metric.Offered < 20) return 0m;
        // Elo is useful pairwise preference evidence, but not an outcome probability. Keep it
        // small enough that it can refine, never overwrite, the Bayesian performance score.
        return Math.Clamp((elo - 1850m) / 50m, -6m, 6m);
    }

    private static decimal CalibratedCommunity(EntityMetric metric, IReadOnlyDictionary<string, EntityMetric> metrics)
    {
        var official = metric.CodexScore ?? 50m;
        var population = metrics.Values.Where(x => x.CodexScore is not null).Select(x => x.CodexScore!.Value).ToArray();
        if (population.Length < 20) return Math.Clamp(50m + (official - 50m) * .75m + EloAdjustment(metric), 0m, 100m);
        var lower = population.Count(x => x < official);
        var equal = population.Count(x => x == official);
        var percentile = (lower + equal * .5m) / population.Length;
        // Percentiles restore separation when the upstream Bayesian score has many values tied
        // at 100. Raw score still contributes 20%; global Elo can break close preference ties.
        var percentileScore = 35m + percentile * 55m;
        return Math.Clamp(official * .20m + percentileScore * .80m + EloAdjustment(metric), 0m, 100m);
    }

    private static decimal StageAdjustment(CardDefinition card, RunContext context, bool fillsNeed, bool archetypeFit, bool conflict, int deckSize)
    {
        if (context.Act <= 1) return 0m;
        var text = (card.Id + " " + card.Description).ToUpperInvariant();
        var scaling = archetypeFit || Has(text, "EACH TURN", "FOR EACH", "WHENEVER", "PERMANENT", "КАЖДЫЙ ХОД", "ЗА КАЖД", "НАВСЕГДА", "FOCUS", "ФОКУС");
        if (scaling && !conflict) return context.Act == 3 ? 2m : 1m;
        var marginal = !fillsNeed && (card.Damage > 0 || card.Block > 0 || card.Draw <= 0);
        if (!marginal) return 0m;
        var basePenalty = context.Act == 2 ? -3m : -8m;
        if (deckSize >= 30) basePenalty -= context.Act == 3 ? 5m : 2m;
        return basePenalty;
    }

    private static bool Addresses(CardDefinition card, string need) => need switch
    {
        "защита" => card.Block > 0,
        "быстрый урон" => card.Damage > 0 && card.Cost <= 2,
        "масштабирование" => card.Type.Contains("power", StringComparison.OrdinalIgnoreCase) || Has(card, "strength", "dexterity", "focus", "сила", "ловкость"),
        "добор" => card.Draw > 0,
        "энергия" => card.Energy > 0,
        _ => false
    };

    private static string Impact(CardDefinition card, IReadOnlyList<CardDefinition> deck, IReadOnlyList<string> needs, double averageCost)
    {
        var newAverage = deck.Count == 0 ? card.Cost : (averageCost * deck.Count + Math.Max(0, card.Cost)) / (deck.Count + 1);
        var changes = new List<string> { $"ср. стоимость {averageCost:0.0}→{newAverage:0.0}" };
        if (card.Damage > 0) changes.Add($"урон +{card.Damage}");
        if (card.Block > 0) changes.Add($"блок +{card.Block}");
        if (card.Draw > 0) changes.Add($"добор +{card.Draw}");
        if (card.Energy > 0) changes.Add($"энергия +{card.Energy}");
        var covered = needs.Where(need => Addresses(card, need)).ToArray();
        if (covered.Length > 0) changes.Add("закрывает: " + string.Join(", ", covered));
        return "После выбора: " + string.Join(" · ", changes) + ".";
    }

    internal static IReadOnlyList<string> DetectArchetypes(string character, IEnumerable<CardDefinition> deck, int floor)
    {
        var candidates = ArchetypePreferences.Options(character).Where(x => x != "Авто").ToArray();
        var scores = candidates.ToDictionary(x => x, _ => 0, StringComparer.OrdinalIgnoreCase);
        foreach (var card in deck)
        {
            var text = (card.Id + " " + card.Description).ToUpperInvariant();
            foreach (var candidate in candidates)
            {
                if (!MatchesArchetype(text, card, candidate)) continue;
                var value = 2;
                if (card.Type.Contains("power", StringComparison.OrdinalIgnoreCase) || card.Type.Contains("能力", StringComparison.Ordinal)) value += 2;
                value += CardTaxonomy.RarityName(card.Rarity) switch { "Редкая" => 2, "Необычная" => 1, _ => 0 };
                if (Has(text, "FOR EACH", "WHENEVER", "DOUBLE", "INCREASE", "ЗА КАЖД", "КОГДА", "УДВО", "УВЕЛИЧ", "每有", "每当", "每张", "每层", "翻倍", "双倍", "增加", "提高")) value += 2;
                scores[candidate] += value;
            }
        }
        var best = scores.Values.DefaultIfEmpty(0).Max();
        var threshold = floor <= 15 ? 3 : 4;
        if (best < threshold) return [];
        // Commit early on one convincing engine. A second direction is shown only when its
        // evidence is nearly tied and independently strong, avoiding noisy starter-card labels.
        return scores.Where(x => x.Value == best || x.Value >= 5 && x.Value >= best - 1)
            .OrderByDescending(x => x.Value).Select(x => x.Key).Take(2).ToArray();
    }

    private static IEnumerable<string> CompetingArchetypes(string character, string selected) =>
        ArchetypePreferences.Options(character).Where(x => x != "Авто" && x != selected);

    private static bool CompatibleArchetypes(string selected, string candidate) =>
        (selected is "Мороз" or "Молнии" && candidate == "Фокус") ||
        (selected == "Фокус" && candidate is "Мороз" or "Молнии") ||
        ((selected is "Бесцветные карты" or "Звёзды") &&
         (candidate is "Бесцветные карты" or "Звёзды"));

    private static decimal ArchetypeBonus(CardDefinition card, IEnumerable<string> archetypes, IReadOnlyList<CardDefinition> deck)
    {
        var text = (card.Id + " " + card.Description).ToUpperInvariant();
        foreach (var archetype in archetypes)
            if (MatchesArchetype(text, card, archetype))
                return archetype == "Бесцветные карты" ? RegentColorlessArchetype.Bonus(card, deck) : 16m;
        return 0;
    }

    // Text = ID + localized description + language-neutral signals (CardDefinition.Signals).
    // 6.23: Russian tokens follow the game's own terms (Exhaust = «сжигает», Doom = «злой рок»,
    // Forge = «закаляет», Frost = «сфера льда»); "РАН" matched «выбранную» and "STAR" «start».
    private static bool MatchesArchetype(string text, CardDefinition card, string archetype) => MatchesArchetypeText(text + " " + card.Signals, card, archetype);

    // One archetype matcher for scoring, detection and tags (CardSemanticTags had its own copy).
    internal static bool CardMatchesArchetype(CardDefinition card, string archetype) =>
        MatchesArchetype((card.Id + " " + card.Description).ToUpperInvariant(), card, archetype);

    private static bool MatchesArchetypeText(string text, CardDefinition card, string archetype) => archetype switch
    {
        "Сила" => Has(text, "STRENGTH", "СИЛА", "]СИЛ", " СИЛЫ", " СИЛУ", "力量"),
        "Истощение" => Has(text, "EXHAUST", "ИСТОЩ", "СЖИГА", "СЖЕЧ", "СОЖЖ", "ПЕПЛ", "消耗"),
        "Блок" => card.Block > 0 || Has(text, "BLOCK", "БЛОК", "格挡"),
        "Саморанение" => Has(text, "BLOOD", "HP_LOSS", "HPLOSS", "LOSE ", "ПОТЕРЯЙТЕ", "ТЕРЯЕТЕ") || MatchesChineseHpLoss(text),
        "Уязвимость" => Has(text, "VULNERABLE", "УЯЗВИМОСТ", "BASH", "UPPER_CUT", "TRIP", "易伤"),
        "Яд" => Has(text, "POISON", "ЯД", "中毒"),
        "Заточки" => Has(text, "SHIV", "ЗАТОЧК", "BLADE_DANCE", "ACCURACY", "小刀"),
        "Сброс" => Has(text, "DISCARD", "СБРОС", "СБРАСЫВ", "DAGGER_THROW", "REFLEX", "TACTICIAN", "丢弃", "弃牌"),
        "Молнии" => Has(text, "LIGHTNING", "МОЛНИ", "闪电"),
        "Мороз" => Has(text, "FROST", "МОРОЗ", "ЛЬДА", "ЛЁД", "ЛЬДОМ", "冰霜"),
        "Фокус" => Has(text, "FOCUS", "ФОКУС", "集中"),
        "Нулевая стоимость" => card.Cost == 0 || Has(text, "ZERO", "0 COST", "0[ENERGY:", "0费", "耗能变为0", "免费", "БЕСПЛАТ", "ALL_FOR_ONE", "SCRAPE"),
        "Звёзды" => Has(text, "[STAR:", "STARS", "STARCOST", " STAR ", "ЗВЁЗД", "ЗВЕЗД", "辉星"),
        "Кузня" => Has(text, "FORGE", "КУЗН", "SMITH", "ЗАКАЛ", "铸造"),
        "Бесцветные карты" => RegentColorlessArchetype.IsMatch(card),
        "Души" => Has(text, "SOUL", "ДУШ", "灵魂"),
        "Гибель" => Has(text, "DOOM", "ГИБЕЛ", "ПОГИБ", "ЗЛОЙ РОК", "ЗЛОГО РОК", "灾厄"),
        "Призыв" => Has(text, "SUMMON", "ПРИЗЫВ", "ПРИЗЫВА", "召唤"),
        _ => false
    };

    private static bool MatchesChineseHpLoss(string text)
    {
        if (Has(text, "失去生命", "失去过生命") && !Has(text, "敌人失去生命")) return true;
        var index = 0;
        while ((index = text.IndexOf("失去", index, StringComparison.Ordinal)) >= 0)
        {
            var precededByEnemy = index >= 2 && text.AsSpan(index - 2, 2).SequenceEqual("敌人");
            var window = text.Substring(index, Math.Min(8, text.Length - index));
            if (!precededByEnemy && window.Contains("生命", StringComparison.Ordinal)) return true;
            index += 2;
        }
        return false;
    }

    private static string Role(CardDefinition card)
    {
        var roles = new List<string>();
        if (card.Type.Contains("attack", StringComparison.OrdinalIgnoreCase) || card.Type.Contains("攻击", StringComparison.Ordinal)) roles.Add("атака");
        if (card.Block > 0) roles.Add("защита");
        if (card.Draw > 0) roles.Add("добор");
        if (card.Energy > 0) roles.Add("энергия");
        if (card.Type.Contains("power", StringComparison.OrdinalIgnoreCase) || card.Type.Contains("能力", StringComparison.Ordinal)) roles.Add("талант");
        return roles.Count == 0 ? "навык" : string.Join("+ ", roles);
    }
    private static bool IsEnergyRelic(string id) => RelicKnowledge.GivesEnergy(id);
    private static bool Has(CardDefinition card, params string[] tokens) => tokens.Any(x => (card.Id + " " + card.Description).Contains(x, StringComparison.OrdinalIgnoreCase));
    private static bool Has(string text, params string[] tokens) => tokens.Any(x => text.Contains(x, StringComparison.OrdinalIgnoreCase));
}
