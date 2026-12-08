using BuildAdvisor.Data;

namespace BuildAdvisor.Integration;

// Runs at startup without network access. These scenarios guard the recommendation model,
// every playable character, every manual archetype, and API taxonomy used by search filters.
internal static class BuildAdvisorRegression
{
    public static string LastError { get; private set; } = "";
    // While true, personal data (diary, local .run files) is ignored so the matrix is hermetic.
    public static bool IsRunning { get; private set; }

    public static bool Run()
    {
        IsRunning = true;
        try
        {
            RarityFormatsAreStable();
            LocalizationIsBilingual();
            LanguageSelectionAndTrilingualFallbacks();
            EnglishAdviceHasNoRussianFragments();
            ChineseDictionaryAndWordBoundariesAreValid();
            ChineseAdviceHasNoRussianFragments();
            ChineseThemeAndHeightEstimation();
            ChineseCatalogMatchesArchetypes();
            EventAdviceIsBilingual();
            EnglishTagReferenceIsComplete();
            ChineseTagReferenceIsComplete();
            SemanticTagContractIsComplete();
            ExplainabilityAndConfidenceAreStable();
            UserFacingFormulaIsSimpleAndExact();
            OfficialMetricsAreParsedAndUsed();
            ShopBasketStaysWithinBudget();
            CoreNeedsWorkForEveryCharacter();
            DefensiveCardWinsWhenDefenseIsNeeded();
            ExpensiveDeckValuesEnergy();
            PickCoachDoesNotReplaceCommunityScore();
            DeckSizeAndDuplicatesAreAccountedFor();
            CompoundBloatPenaltyGrowsByAct();
            LearnedChoiceAdjustmentIsBounded();
            LearnedSkipModelIsAvailableAndDirectional();
            AutoPickFollowsTheVerdict();
            EternalCardsAreNotRemovalTargets();
            AncientRelicsAreValuedAtTheirAct();
            StatisticsFollowTheGameVersion();
            RelicSynergiesAreCorpusVerified();
            InterfaceStylesAreReadableAndDistinct();
            TakeSkipIsMeasuredFromTheThreshold();
            ShopBasketAndRemovalAdvice();
            CampfireRelicOptions();
            BossThreatRefinesInsteadOfDominating();
            SegmentRiskIsCalibratedAndDirectional();
            ActionPlanExplainsAlternatives();
            UpgradePlanRejectsAlreadyUpgradedCards();
            EventCardActionsUseTheCorrectDirection();
            ShopBadgesStayAboveTheirSlots();
            PooledHolderBadgesLeaveForeignScreens();
            FrameTasksAndHoverCardsWithoutGodotVirtuals();
            CalibratedWeightsScaleHandAdjustments();
            CoopAdviceUsesTeammateDecks();
            RussianCatalogMatchesArchetypes();
            PanelSummaryAndTierColours();
            ArchetypeSelectionResetsBetweenRuns();
            ManualArchetypeOverridesGenericPowerAndLateBloat();
            StrongEarlyCardDetectsArchetype();
            EveryManualArchetypeMatchesItsSignal();
            RegentColorlessEngineNeedsBothHalves();
            StarterDetectionUsesRarity();
            StarterStrikesDoNotSatisfyEarlyDamage();
            LowPercentMetricsStayLow();
            EventHintsMatchWholeWords();
            LiftFieldsAreParsed();
            TakeSkipUsesOneScale();
            CharacterMetricsIgnoreOffClassRows();
            ShopPriceNoteShowsRemainingGold();
            NewTextIsTranslated();
            UpgradeDataIsParsed();
            UpgradedOfferScoresHigher();
            UpgradedDeckAndPlannerUseUpgradeValue();
            TierOverridesApply();
            BracketMapsToSupportedValues();
            EventKeysAndMetricsParse();
            EventAdviceUsesCommunityLift();
            SlipperyBridgeFollowsTheCardAtStake();
            RefreshUsesPickCoachAnswer();
            CoachBonusIsRelativeToTheOffer();
            PotionAdviceRespectsSlots();
            ScoreBreakdownGroupsAdjustments();
            Release620TextIsTranslated();
            CampfireAdviceWeighsHpRiskAndUpgrade();
            RelicAdviceFollowsDeckNeeds();
            RunReviewComparesChoicesWithAdvice();
            TranslationReplacesWholeWords();
            RecycledGridBadgesFollowCards();
            RoutePlannerWeighsRewardsAgainstHp();
            ArchetypeDirectionUsesCommunityClusters();
            LastError = "";
            return true;
        }
        catch (Exception error)
        {
            LastError = error.Message;
            return false;
        }
        finally { IsRunning = false; }
    }

    // 6.17.0: TWIN_STRIKE/PERFECTED_STRIKE contain "STRIKE" but are reward cards.
    private static void StarterDetectionUsesRarity()
    {
        var strike = Card("STRIKE_IRONCLAD", "Attack", damage: 6, rarity: "basic");
        var twin = Card("TWIN_STRIKE", "Attack", damage: 5, rarity: "common");
        var perfected = Card("PERFECTED_STRIKE", "Attack", cost: 2, damage: 6, rarity: "common");
        var bash = Card("BASH", "Attack", cost: 2, damage: 8, rarity: "basic");
        var fixture = Card("STRIKE", "Attack", damage: 6, rarity: "");
        if (!CardTaxonomy.IsStarterCopy(strike, "STRIKE") || CardTaxonomy.IsStarterCopy(twin, "STRIKE") ||
            CardTaxonomy.IsStarterCopy(perfected, "STRIKE") || CardTaxonomy.IsStarterCopy(bash, "STRIKE") ||
            !CardTaxonomy.IsStarterCopy(fixture, "STRIKE"))
            throw new InvalidOperationException("Starter Strike detection must use rarity, not an ID substring.");
    }

    // 6.17.0: five starter Strikes used to hide the Act 1 "fast damage" need.
    private static void StarterStrikesDoNotSatisfyEarlyDamage()
    {
        var catalog = new[]
        {
            Card("STRIKE", "Attack", damage: 6, rarity: "basic"), Card("DEFEND", "Skill", block: 5, rarity: "basic"),
            Card("BASH", "Attack", cost: 2, damage: 8, rarity: "basic"), Card("QUICK_PICK", "Attack", damage: 9)
        }.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        var deck = Enumerable.Repeat("STRIKE", 5).Concat(Enumerable.Repeat("DEFEND", 4)).Append("BASH").ToArray();
        var context = new RunContext("ironclad", deck, [], 0, 1, 3, 80, 80, 99, null, 1.1m, 6, 4, 0, []);
        var result = DeckBuildScoring.Evaluate(context, ["QUICK_PICK"], catalog, Metrics("QUICK_PICK"));
        if (!result.Needs.Contains("быстрый урон"))
            throw new InvalidOperationException("Starter deck in Act 1 must still need fast damage.");
        if (result.Needs.Contains("защита"))
            throw new InvalidOperationException("Floor 3 with full HP must not demand defense from starter Defends.");
    }

    // 6.17.0: rates are percent in the API; a 0.8% pick rate must not become 80%.
    private static void LowPercentMetricsStayLow()
    {
        using var document = System.Text.Json.JsonDocument.Parse("{\"rows\":[{\"id\":\"POPULAR\",\"win_rate\":51.0,\"pick_rate\":45.0,\"picks\":900},{\"id\":\"NICHE\",\"win_rate\":0.9,\"pick_rate\":0.8,\"picks\":40}]}");
        var parsed = SpireCodexMetricsClient.ParseMetrics(document.RootElement, "cards");
        if (parsed["NICHE"].PickRate != .008m || parsed["NICHE"].WinRate != .009m || parsed["POPULAR"].PickRate != .45m)
            throw new InvalidOperationException("Percent metrics must be scaled once per response.");
        using var fractions = System.Text.Json.JsonDocument.Parse("{\"rows\":[{\"id\":\"OLD\",\"win_rate\":0.52,\"pick_rate\":0.3}]}");
        if (SpireCodexMetricsClient.ParseMetrics(fractions.RootElement, "cards")["OLD"].PickRate != .3m)
            throw new InvalidOperationException("Fraction metrics must stay fractions.");
    }

    // 6.17.0: "DAM" (Dam fragment) used to match every option mentioning DAMAGE.
    private static void EventHintsMatchWholeWords()
    {
        var context = new RunContext("ironclad", [], [], 0, 1, 5, 80, 80, 150, null, 1m, 0, 0, 0, []);
        var advice = LocalDeckAdvisor.ForEvent(context, ["Deal 10 damage to all enemies"]);
        if (advice.Contains("повторный выбор награды", StringComparison.Ordinal))
            throw new InvalidOperationException("Event hint matched DAM inside DAMAGE.");
    }

    // 6.18.0: lift, lift_n and use_rate come from the API.
    private static void LiftFieldsAreParsed()
    {
        using var document = System.Text.Json.JsonDocument.Parse("{\"rows\":[{\"id\":\"A\",\"win_rate\":48.3,\"pick_rate\":22.1,\"lift\":12.4,\"lift_n\":15735,\"picks\":15735},{\"id\":\"P\",\"win_rate\":37.3,\"lift\":-1.5,\"lift_n\":900,\"use_rate\":63.8}]}");
        var parsed = SpireCodexMetricsClient.ParseMetrics(document.RootElement, "potions");
        if (parsed["A"].Lift != 12.4m || parsed["A"].LiftSamples != 15735 || parsed["P"].Lift != -1.5m || parsed["P"].UseRate != .638m)
            throw new InvalidOperationException("Lift fields were not parsed.");
    }

    // 6.18.0: take/skip on one win-rate scale, skip = 0 (M1).
    private static void TakeSkipUsesOneScale()
    {
        OfferScore Offer(string id, decimal final, decimal community, decimal? lift, int samples) =>
            new(id, id, final, community, final - community, "", "", .9m, CommunityLift: lift, LiftSamples: samples);
        var strong = new BuildAssessment("", [], [], 1m, 30, [Offer("STRONG", 70m, 70m, 6m, 5000), Offer("WEAK", 30m, 30m, 0.2m, 5000)]);
        var verdict = TakeSkipModel.Evaluate(strong);
        if (!verdict.Take || verdict.Best?.Id != "STRONG" || verdict.WinDelta != 6m)
            throw new InvalidOperationException("Take/skip did not take a clearly positive card.");
        // A bloated deck turns a decent card negative: the deck adjustment uses the same scale.
        var bloated = new BuildAssessment("", [], [], 1m, 30, [Offer("STRONG", 30m, 70m, 6m, 5000)]);
        if (TakeSkipModel.Evaluate(bloated).Take || TakeSkipModel.WinDelta(bloated.Offers[0]) != -1.6m)
            throw new InvalidOperationException("Deck penalties must be able to make skipping better.");
        if (TakeSkipModel.EvidenceLabel(120) != "низкая" || TakeSkipModel.EvidenceLabel(1000) != "высокая")
            throw new InvalidOperationException("Evidence labels changed.");
        // Without an API lift the Codex-score fit is used: score 27 is the zero point.
        if (TakeSkipModel.WinDelta(Offer("NOLIFT", 27m, 27m, null, 0)) != 0m)
            throw new InvalidOperationException("Score-to-lift conversion changed its zero point.");
    }

    // 7.3: selectable interface styles: the standard parchment (unchanged) and one per character.
    private static void InterfaceStylesAreReadableAndDistinct()
    {
        var styles = BuildAdvisor.UI.UiStyles.All;
        var ids = new[] { "parchment", "ironclad", "silent", "defect", "regent", "necrobinder" };
        if (!styles.Select(x => x.Id).SequenceEqual(ids) || styles.Select(x => x.Name).Distinct().Count() != 6)
            throw new InvalidOperationException("Style list changed: " + string.Join(",", styles.Select(x => x.Id)));
        // The standard look is the 6.24 parchment, colour for colour.
        var parchment = BuildAdvisor.UI.UiStyles.Parchment;
        if (parchment.Paper != new Godot.Color("e9dcc0") || parchment.Ink != new Godot.Color("3a2a1a") || parchment.Accent != new Godot.Color("8e2b22") ||
            parchment.SealFill != new Godot.Color("8e2b22") || parchment.SealRim != new Godot.Color("c9a24a") || parchment.PanelRadius != 6 || parchment.SealRadii != (37, 37, 37, 37))
            throw new InvalidOperationException("The standard parchment style changed.");
        // Hermetic: regressions see the standard style and cannot change the saved one.
        BuildAdvisor.UI.UiStyles.Current = BuildAdvisor.UI.UiStyles.Defect;
        if (!ReferenceEquals(BuildAdvisor.UI.UiStyles.Current, parchment))
            throw new InvalidOperationException("A regression changed the interface style.");
        if (!ReferenceEquals(BuildAdvisor.UI.UiStyles.Resolve(" REGENT "), BuildAdvisor.UI.UiStyles.Regent) ||
            !ReferenceEquals(BuildAdvisor.UI.UiStyles.Resolve("neon"), parchment) || !ReferenceEquals(BuildAdvisor.UI.UiStyles.Resolve(null), parchment))
            throw new InvalidOperationException("A saved style id is resolved wrongly.");
        double Contrast(Godot.Color a, Godot.Color b) => BuildAdvisor.UI.AdvisorTheme.Contrast(a, b);
        foreach (var style in styles)
        {
            if (Contrast(style.Ink, style.Paper) < 7 || Contrast(style.Ink, style.PaperDark) < 7 || Contrast(style.Ink, style.Field) < 7 || Contrast(style.Ink, style.Section) < 7)
                throw new InvalidOperationException($"Style {style.Id}: body text contrast is too low.");
            if (Contrast(style.InkSoft, style.Paper) < 4.5 || Contrast(style.Accent, style.Paper) < 4.5 || Contrast(style.SealInk, style.SealFill) < 4.5)
                throw new InvalidOperationException($"Style {style.Id}: secondary text, accent or seal contrast is too low.");
            if (HasCyrillic(ModLocalization.Translate(style.Name, AdvisorLanguage.English)))
                throw new InvalidOperationException($"Style {style.Id}: the name is not translated.");
            // Ornaments stay inside the panel; header details stay in the free strip between the
            // title and the close button (corner rivets excepted).
            var shapes = BuildAdvisor.UI.UiOrnaments.For(style, 640f, 984f, 146f);
            if ((style.Id == "parchment") != (shapes.Count == 0))
                throw new InvalidOperationException($"Style {style.Id}: ornament presence is wrong.");
            if (style.Id != "parchment" && !shapes.Any(x => x.Anim.Length > 0))
                throw new InvalidOperationException($"Style {style.Id}: no animated detail.");
            foreach (var point in shapes.SelectMany(x => x.Points))
            {
                var corner = (point.X < 20 || point.X > 620) && (point.Y < 20 || point.Y > 964);
                var onRule = Math.Abs(point.Y - 146f) <= 8;
                var inHeader = point.X >= BuildAdvisor.UI.UiOrnaments.HeaderLeft && point.X <= BuildAdvisor.UI.UiOrnaments.HeaderRight &&
                               point.Y >= BuildAdvisor.UI.UiOrnaments.HeaderTop && point.Y <= BuildAdvisor.UI.UiOrnaments.HeaderBottom;
                if (point.X < 0 || point.X > 640 || point.Y < 0 || point.Y > 984 || !(corner || onRule || inHeader))
                    throw new InvalidOperationException($"Style {style.Id}: an ornament leaves its area at {point.X:0},{point.Y:0}.");
            }
        }
        if (styles.Select(x => x.Paper).Distinct().Count() != 6 || styles.Select(x => x.Accent).Distinct().Count() != 6 || styles.Select(x => x.SealRadii).Distinct().Count() < 5)
            throw new InvalidOperationException("Styles are not visually distinct.");
        // Tier colours do not depend on the style.
        if (BuildAdvisor.UI.AdvisorTheme.TierColors("S").Frame != new Godot.Color("7d3fb0"))
            throw new InvalidOperationException("Tier colours changed.");
    }

    // 7.3.1: the take/skip number is the distance to the take threshold. Lifts are read relative to
    // the centre and spread of the statistics in use, so the bracket does not move the verdict
    // (7.2: "a10" lifts are 2 pp lower than "all", every card was negative at ascension 10), and
    // the threshold follows the winners' skip rate per act (act 1 advises taking most rewards).
    private static void TakeSkipIsMeasuredFromTheThreshold()
    {
        var frame = new TakeSkipFrame(9m, 6m, -0.5m);
        OfferScore Offer(string id, decimal lift, TakeSkipFrame? f) =>
            new OfferScore(id, id, 60m, 60m, 0m, "", "", .9m, CommunityLift: lift, LiftSamples: 5000) { Frame = f };
        BuildAssessment Reward(params OfferScore[] offers) => new("", [], [], 1m, 30, offers);
        var good = Reward(Offer("A", 10m, frame), Offer("B", 7m, frame));
        var verdict = TakeSkipModel.Evaluate(good);
        if (!verdict.Take || verdict.Best?.Id != "A" || verdict.WinDelta != 1.5m || TakeSkipModel.WinDelta(good.Offers[1]) != -1.5m)
            throw new InvalidOperationException("A card above the threshold must be taken: " + verdict.WinDelta);
        var weak = Reward(Offer("A", 8m, frame), Offer("B", 6m, frame));
        if (TakeSkipModel.Evaluate(weak).Take || AutoPickSettings.Decide(weak).Action != AutoPickAction.Skip)
            throw new InvalidOperationException("Cards below the threshold (positive raw lift) must advise skipping.");
        // The same reward in a bracket whose lifts are 2 pp lower and a quarter wider.
        var shifted = new TakeSkipFrame(7m, 7.5m, -0.5m);
        if (TakeSkipModel.WinDelta(Offer("A", 7m + 1m * 1.25m, shifted)) != TakeSkipModel.WinDelta(Offer("A", 10m, frame)) ||
            TakeSkipModel.WinDelta(Offer("A", 8.25m, frame)) >= 0m)
            throw new InvalidOperationException("The bracket's centre and spread must not move the verdict.");
        if (TakeSkipModel.WinDelta(Offer("R", 7m, null)) != 7m)
            throw new InvalidOperationException("Offers outside a card reward (relics) must keep the raw scale.");
        // Thresholds: a high skip probability raises it; act 1 is the most lenient at a normal deck size.
        if (TakeSkipCalibration.Bar(1, 12, 12, 85) - TakeSkipCalibration.Bar(1, 12, 12, 50) != TakeSkipCalibration.SkipWeight * 3.5m ||
            TakeSkipCalibration.Bar(1, 12, 12, 30) >= TakeSkipCalibration.Bar(2, 20, 20, 30) ||
            TakeSkipCalibration.Bar(3, 40, 25, 30) >= TakeSkipCalibration.Bar(3, 25, 25, 30))
            throw new InvalidOperationException("Take thresholds are off.");
        // The scale of a metrics set: median and interquartile range of lifts with enough samples.
        Dictionary<string, EntityMetric> Metrics(decimal shift) => Enumerable.Range(0, 41).ToDictionary(i => "C" + i,
            i => new EntityMetric("C" + i, "C" + i, null, 50m, 5000, Lift: shift + i * .25m, LiftSamples: i == 40 ? 10 : 5000), StringComparer.OrdinalIgnoreCase);
        var all = TakeSkipModel.Scale(Metrics(4m)); var a10 = TakeSkipModel.Scale(Metrics(2m));
        if (all is not { Center: 9m, Spread: 5m } || a10 is not { Center: 7m, Spread: 5m } || TakeSkipModel.Scale(new Dictionary<string, EntityMetric>()) is not null)
            throw new InvalidOperationException($"Lift scale is wrong: {all} / {a10}");
        // The scale is taken over the character's own cards when the catalogue knows them.
        var pool = Enumerable.Range(0, 41).ToDictionary(i => "C" + i, i => new CardDefinition("C" + i, "C" + i, i < 21 ? "defect" : "ironclad", "Attack", 1, 6, 0, 0, 0, "common", "", new HashSet<string>(), null), StringComparer.OrdinalIgnoreCase);
        if (TakeSkipModel.Scale(Metrics(4m), pool, "defect") is not { Center: 6.5m } || TakeSkipModel.Scale(Metrics(4m), pool, "silent") is not { Center: 9m })
            throw new InvalidOperationException("The lift scale ignores the character's own pool.");
        // End to end: the same reward under "all" and under shifted "a10" statistics gets the same verdict.
        var context = new RunContext("ironclad", ["STRIKE_IRONCLAD", "BASH"], [], 10, 1, 5, 50, 80, 99, null, 1m, 2, 0, 0, []);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);
        decimal Delta(decimal shift) => TakeSkipModel.WinDelta(DeckBuildScoring.Evaluate(context, ["C30"], catalog, Metrics(shift)).Offers[0]);
        if (Delta(4m) != Delta(2m) || Delta(4m) <= 0m || DeckBuildScoring.Evaluate(context, ["C30"], catalog, Metrics(4m)).Offers[0].Frame is null)
            throw new InvalidOperationException($"Card evaluation depends on the bracket: {Delta(4m)} vs {Delta(2m)}");
        var english = ModLocalization.Translate(AdviceSummaries.SkipExplanation(TakeSkipModel.Evaluate(weak)) + "\n" + AdviceSummaries.SkipExplanation(verdict) + "\n" +
            AdviceSummaries.ForCards(weak)!.Detail + "\n" + AdviceSummaries.ForCards(good)!.Detail + "\n" + TakeSkipModel.Evaluate(weak).Text + "\n" + verdict.Text + "\n" +
            "Порог взятия: середина статистики +9.0 п.п. лифта и поправка -0.5 п.п. на акт, размер колоды и частоту пропусков; у этой карты +10.0 п.п. с поправками колоды.", AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Take/skip text is not translated: " + english);
    }

    // 6.18.0: per-character rows replace global rows only with a real share of the sample.
    private static void CharacterMetricsIgnoreOffClassRows()
    {
        var global = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            ["OWN"] = new("OWN", "Own", .3m, .40m, 10000, Lift: 4m, LiftSamples: 10000),
            ["OFFCLASS"] = new("OFFCLASS", "Off", .2m, .30m, 26000, Lift: -1.7m, LiftSamples: 26000),
            ["COLORLESS"] = new("COLORLESS", "Colorless", .2m, .35m, 8000, Lift: 2m, LiftSamples: 8000)
        };
        var specific = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            ["OWN"] = new("OWN", "Own", .3m, .41m, 9700, Lift: 4.5m, LiftSamples: 9700),
            ["OFFCLASS"] = new("OFFCLASS", "Off", .2m, .50m, 514, Lift: 15.6m, LiftSamples: 514),
            ["COLORLESS"] = new("COLORLESS", "Colorless", .2m, .37m, 2000, Lift: 3m, LiftSamples: 2000),
            ["ONLY_HERE"] = new("ONLY_HERE", "Only", .2m, .37m, 50, Lift: 1m, LiftSamples: 50)
        };
        var merged = SpireCodexMetricsClient.Merge(global, specific);
        if (merged["OWN"].Lift != 4.5m || merged["COLORLESS"].Lift != 3m || merged["OFFCLASS"].Lift != -1.7m || !merged.ContainsKey("ONLY_HERE"))
            throw new InvalidOperationException("Character metric merge kept a survivor-biased off-class row or dropped a valid one.");
    }

    // 6.18.0: shop badges show what is left after buying (L3).
    private static void ShopPriceNoteShowsRemainingGold()
    {
        if (MerchantPatch.PriceNote(75, 120) != "цена 75 · после покупки останется 45 золота" ||
            MerchantPatch.PriceNote(150, 120) != "цена 150 · не хватает 30 золота" || MerchantPatch.PriceNote(0, 120) != "")
            throw new InvalidOperationException("Shop price note is wrong.");
    }

    // 6.18.0: every new user-facing line has an English translation.
    private static void NewTextIsTranslated()
    {
        OfferScore Offer(decimal final, decimal? lift, int samples) => new("X", "Card", final, final, 0m, "", "", .9m, CommunityLift: lift, LiftSamples: samples);
        var take = TakeSkipModel.Evaluate(new BuildAssessment("", [], [], 1m, 20, [Offer(70m, 6m, 5000)])).Text;
        var skip = TakeSkipModel.Evaluate(new BuildAssessment("", [], [], 1m, 20, [Offer(30m, .1m, 120)])).Text;
        var metric = new EntityMetric("R", "Relic", null, .4m, 900, Lift: 4.1m, LiftSamples: 900);
        var raw = string.Join("\n", take, skip, MerchantPatch.PriceNote(75, 120), MerchantPatch.PriceNote(150, 120),
            BuildAdvisor.UI.AdviceText.Lift(metric), EventOptionPatch.DeadlyWarning,
            "Взять или пропустить: " + take + ".", "Игроки в похожих ситуациях пропускали награду в 30% случаев.",
            "Card: 70/100 · +6.0 п.п. · уверенность высокая", "Автовыбор", "Офлайн");
        var english = ModLocalization.Translate(raw, AdvisorLanguage.English);
        if (System.Text.RegularExpressions.Regex.IsMatch(english, "[А-Яа-яЁё]"))
            throw new InvalidOperationException("6.18 text is not fully translated: " + english);
    }

    private static void EventAdviceIsBilingual()
    {
        var russian = "BUILD ADVISOR · выбор в событии\nЦель: удаление. Выберите от 1 до 2 карт.\n" +
                      "Высокая оценка означает лучший выбор именно для этой цели.\n" +
                      "Strike: 82/100 — чем выше оценка, тем выгоднее удалить карту\n" +
                      "Автовыбор на экранах событий отключён: мод не подтверждает выбор и не мешает выбрать несколько карт.";
        var english = ModLocalization.Translate(russian, AdvisorLanguage.English);
        if (System.Text.RegularExpressions.Regex.IsMatch(english, "[А-Яа-яЁё]"))
            throw new InvalidOperationException("English event advice contains untranslated text: " + english);
    }

    private static void EventCardActionsUseTheCorrectDirection()
    {
        var weak = Card("STRIKE", "Attack", damage: 6);
        var strong = Card("RARE_POWER", "Power", rarity: "rare");
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
            { ["STRIKE"] = weak, ["RARE_POWER"] = strong };
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            ["STRIKE"] = new EntityMetric("STRIKE", "Strike", .40m, .30m, 1000, 30m),
            ["RARE_POWER"] = new EntityMetric("RARE_POWER", "Rare Power", .60m, .70m, 1000, 80m)
        };
        var context = new RunContext("ironclad", ["STRIKE", "RARE_POWER"], [], 0, 2, 20, 70, 80, 99, null, 1m, 1, 0, 1, []);
        var remove = EventCardAdvisor.Evaluate(context, ["STRIKE", "RARE_POWER"], catalog, metrics, EventCardPurpose.Remove);
        var upgrade = EventCardAdvisor.Evaluate(context, ["STRIKE", "RARE_POWER"], catalog, metrics, EventCardPurpose.Upgrade);
        if (remove.Offers[0].Id != "STRIKE") throw new InvalidOperationException("Event removal advice did not prefer the weaker starter card.");
        if (upgrade.Offers[0].Id != "RARE_POWER") throw new InvalidOperationException("Event upgrade advice did not prefer the stronger scaling card.");
    }

    private static void LocalizationIsBilingual()
    {
        var english = ModLocalization.Translate("Оценка вариантов · Архетип: Мороз · Обновить", AdvisorLanguage.English);
        if (!english.Contains("Card options", StringComparison.Ordinal) || !english.Contains("Frost", StringComparison.Ordinal) || !english.Contains("Refresh", StringComparison.Ordinal))
            throw new InvalidOperationException("English localization contract failed: " + english);
        if (ModLocalization.Translate("Совет", AdvisorLanguage.Russian) != "Совет")
            throw new InvalidOperationException("Russian localization contract failed.");
    }

    private static void EnglishAdviceHasNoRussianFragments()
    {
        var card = new CardDefinition("EN_CARD", "English Card", "defect", "Skill", 1, 0, 8, 1, 0, "uncommon", "Gain Block. Draw 1.", new HashSet<string>(), null);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["EN_CARD"] = card };
        var context = new RunContext("defect", Enumerable.Repeat("EN_CARD", 18).ToArray(), [], 0, 3, 38, 30, 70, 150, null, 1.2m, 3, 15, 0, [])
        { Route = new RouteSnapshot("monster", [new RouteOption(["elite", "rest_site", "boss"])]) };
        var assessment = DeckBuildScoring.Evaluate(context, ["EN_CARD"], catalog, Metrics("EN_CARD"));
        var score = assessment.Offers[0];
        var raw = assessment.Summary + "\n" + ScoreExplanation.Formula(score) + "\n" + score.TagText + "\n" + score.Impact + "\n" + LocalDeckAdvisor.Snapshot(context) + "\n" +
                  DeckActionPlanner.Create(context, assessment, catalog) + "\n" +
                  ShopPlanBuilder.Create(context, [new ShopItem("EN_CARD", 50)], [], catalog, Metrics("EN_CARD"), new Dictionary<string, EntityMetric>());
        var english = ModLocalization.Translate(raw, AdvisorLanguage.English);
        if (System.Text.RegularExpressions.Regex.IsMatch(english, "[А-Яа-яЁё]"))
            throw new InvalidOperationException("English advice contains untranslated text: " + english);
    }

    private static void EnglishTagReferenceIsComplete()
    {
        foreach (var tag in CardSemanticTags.Reference)
        {
            var english = ModLocalization.Translate(tag.Category + " " + tag.Label + " " + tag.Description, AdvisorLanguage.English);
            if (System.Text.RegularExpressions.Regex.IsMatch(english, "[А-Яа-яЁё]"))
                throw new InvalidOperationException("English tag reference contains untranslated text: " + english);
        }
    }

    private static void UserFacingFormulaIsSimpleAndExact()
    {
        var score = new OfferScore("FORMULA", "Формула", 85m, 78m, 7m, "навык", "",
            Adjustments: [new ScoreAdjustment(12m, "синергия"), new ScoreAdjustment(-5m, "сложность разыгрывания")]);
        var text = ScoreExplanation.Formula(score);
        if (text != "База 78 +12 (синергия) -5 (сложность разыгрывания) = 85/100" ||
            text.Contains("Elo", StringComparison.Ordinal) || text.Contains("Codex", StringComparison.Ordinal) || text.Contains("n=", StringComparison.Ordinal))
            throw new InvalidOperationException("User-facing score formula is not simple or exact: " + text);
    }

    private static void ManualArchetypeOverridesGenericPowerAndLateBloat()
    {
        var frost = new CardDefinition("FROST_ENGINE", "Морозный двигатель", "defect", "Skill", 1, 0, 8, 0, 0, "uncommon", "Channel Frost.", new HashSet<string>(), null);
        var storm = new CardDefinition("STORM", "Гром", "defect", "Power", 1, 0, 0, 0, 0, "rare", "Whenever you play a Power, channel Lightning.", new HashSet<string>(), null);
        var filler = Card("FILLER", "Skill");
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["FROST_ENGINE"] = frost, ["STORM"] = storm, ["FILLER"] = filler };
        var deck = new[] { "FROST_ENGINE" }.Concat(Enumerable.Repeat("FILLER", 37)).ToArray();
        var context = new RunContext("defect", deck, [], 0, 3, 42, 70, 75, 200, null, 1m, 0, 38, 0, []);
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase) { ["STORM"] = new EntityMetric("STORM", "Гром", .4m, .56m, 30000, 94m, "S", 2000m, 50000, 20000) };
        var previous = ArchetypePreferences.Get("defect"); ArchetypePreferences.Set("defect", "Мороз");
        try
        {
            var score = DeckBuildScoring.Evaluate(context, ["STORM"], catalog, metrics, new Dictionary<string, CoachOffer> { ["STORM"] = new("STORM", "Гром", 12m, 5m) }).Offers[0];
            if (score.Final >= 50m || !score.Reason.Contains("конфликт с ручным архетипом", StringComparison.Ordinal) || !score.Reason.Contains("размер колоды", StringComparison.Ordinal))
                throw new InvalidOperationException($"Manual archetype conflict or late-deck discipline failed: {score.Final:F1}; {score.Reason}");
        }
        finally { ArchetypePreferences.Set("defect", previous); }
    }

    private static void StrongEarlyCardDetectsArchetype()
    {
        var engine = new CardDefinition("EARLY_FROST_ENGINE", "Ледяное ядро", "defect", "Power", 1, 0, 0, 0, 0, "rare", "Channel Frost whenever you play a Skill.", new HashSet<string>(), null);
        var result = typeof(DeckBuildScoring).GetMethod("DetectArchetypes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, new object[] { "defect", new[] { engine }, 5 }) as IReadOnlyList<string>;
        if (result is null || !result.Contains("Мороз")) throw new InvalidOperationException("Strong early archetype signal was ignored.");
    }

    private static void OfficialMetricsAreParsedAndUsed()
    {
        using var document = System.Text.Json.JsonDocument.Parse("""{"rows":[{"id":"CODEX_CARD","upgraded":false,"score":82,"tier":"A","elo":2000.5,"win_rate":43.0,"pick_rate":45.3,"picks":30877,"offered":71105,"picked":32219,"pick_rate_by_act":[41.6,48.8,48.3]},{"id":"CODEX_CARD","upgraded":true,"score":100,"tier":"S","elo":2500,"win_rate":70,"picks":10000}]}""");
        var parsed = SpireCodexMetricsClient.ParseMetrics(document.RootElement, "cards");
        var metric = parsed["CODEX_CARD"];
        if (metric.CodexScore != 82m || metric.Tier != "A" || metric.Elo != 2000.5m || metric.Offered != 71105 || metric.PickRateByAct?[1] != .488m)
            throw new InvalidOperationException("Official Spire Codex fields were not parsed, or upgraded metrics overwrote the base card.");

        var card = Card("CODEX_CARD", "Attack", damage: 7);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["CODEX_CARD"] = card };
        var context = new RunContext("test", [], [], 0, 1, 1, 80, 80, 99, null, 1m, 0, 0, 0, []);
        var score = DeckBuildScoring.Evaluate(context, ["CODEX_CARD"], catalog, parsed).Offers[0];
        if (score.Community < 76m || score.Community > 80m || score.Reason.Contains("Elo", StringComparison.Ordinal) || score.Reason.Contains("Codex", StringComparison.Ordinal))
            throw new InvalidOperationException("Official Codex Score/Elo blend was not used.");
    }

    private static void SemanticTagContractIsComplete()
    {
        var missing = CardSemanticTags.RequiredCompatibilityAxes.Where(key => !CardSemanticTags.Supports(key)).ToArray();
        if (missing.Length > 0) throw new InvalidOperationException("Missing semantic axes: " + string.Join(",", missing));
        var card = new CardDefinition("POISON_CLOUD", "Ядовитое облако", "silent", "Skill", 1, 0, 0, 1, 0, "uncommon", "Накладывает 5 яда на всех врагов.", new HashSet<string>(), null);
        var context = new RunContext("silent", [], [], 0, 1, 1, 70, 70, 99, null, 1m, 0, 0, 0, []);
        var tags = CardSemanticTags.Detect(card, context, 92, 25, [], ["Яд"]);
        foreach (var required in new[] { "POISON", "POISON_PRODUCER", "DRAW", "AOE", "ARCHETYPE_FIT", "TOP_PICK" })
            if (!tags.Contains(required)) throw new InvalidOperationException("Semantic detection failed: " + required);
    }

    private static void ExplainabilityAndConfidenceAreStable()
    {
        var card = Card("DRAW_TEST", "Skill", draw: 2);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["DRAW_TEST"] = card, ["ATTACK"] = Card("ATTACK", "Attack", damage: 6), ["DEFEND"] = Card("DEFEND", "Skill", block: 5) };
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase) { ["DRAW_TEST"] = new EntityMetric("DRAW_TEST", "DRAW_TEST", .5m, .99m, 1) };
        var deck = Enumerable.Repeat("ATTACK", 11).Concat(Enumerable.Repeat("DEFEND", 3)).ToArray();
        var context = new RunContext("ironclad", deck, [], 0, 1, 1, 80, 80, 99, null, 1m, 11, 3, 0, []);
        var score = DeckBuildScoring.Evaluate(context, ["DRAW_TEST"], catalog, metrics).Offers[0];
        if (score.Confidence >= .1m || score.Community >= 60m || !score.Impact.Contains("добор +2", StringComparison.Ordinal))
            throw new InvalidOperationException("Confidence shrinkage or counterfactual explanation failed.");
    }

    private static void ShopBasketStaysWithinBudget()
    {
        var catalog = Cards(("SHOP_A", "Покупка А", "Skill", 1, 0, 6, 0, 0), ("SHOP_B", "Покупка Б", "Attack", 1, 8, 0, 0, 0), ("ATTACK", "ATTACK", "Attack", 1, 6, 0, 0, 0), ("DEFEND", "DEFEND", "Skill", 1, 0, 5, 0, 0));
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            ["SHOP_A"] = new EntityMetric("SHOP_A", "Покупка А", .5m, .70m, 1000),
            ["SHOP_B"] = new EntityMetric("SHOP_B", "Покупка Б", .5m, .70m, 1000)
        };
        var deck = Enumerable.Repeat("ATTACK", 4).Concat(Enumerable.Repeat("DEFEND", 3)).ToArray();
        var context = new RunContext("ironclad", deck, [], 0, 1, 1, 80, 80, 100, null, 1m, 4, 3, 0, []);
        var plan = ShopPlanBuilder.Create(context, [new ShopItem("SHOP_A", 50), new ShopItem("SHOP_B", 50)], [], catalog, metrics, new Dictionary<string, EntityMetric>());
        if (!plan.Contains("100/100 золота", StringComparison.Ordinal))
            throw new InvalidOperationException("Shop basket budget optimization failed.");
    }

    private static void RarityFormatsAreStable()
    {
        var cases = new[]
        {
            ("common", "Обычная"), ("CARD_RARITY_COMMON", "Обычная"), ("Обычная", "Обычная"),
            ("uncommon", "Необычная"), ("CARD_RARITY_UNCOMMON", "Необычная"), ("Необычная", "Необычная"),
            ("rare", "Редкая"), ("CARD_RARITY_RARE", "Редкая"), ("Редкая", "Редкая")
        };
        foreach (var (raw, expected) in cases)
        {
            var card = Card("RARITY_TEST", "Skill", rarity: raw);
            if (CardTaxonomy.RarityName(raw) != expected || !CardTaxonomy.MatchesRarity(card, expected))
                throw new InvalidOperationException($"Rarity mapping failed: {raw} -> {expected}.");
        }
    }

    private static void CoreNeedsWorkForEveryCharacter()
    {
        var catalog = new[]
        {
            Card("ATTACK", "Attack", damage: 6), Card("DEFEND", "Skill", block: 5),
            Card("HEAVY_ATTACK", "Attack", cost: 3, damage: 15), Card("HEAVY_BLOCK", "Skill", cost: 2, block: 10),
            Card("BLOCK_PICK", "Skill", block: 12), Card("QUICK_PICK", "Attack", damage: 9),
            Card("SCALE_PICK", "Power"), Card("DRAW_PICK", "Skill", draw: 2),
            Card("ENERGY_PICK", "Skill", energy: 1)
        }.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        var metrics = Metrics("BLOCK_PICK", "QUICK_PICK", "SCALE_PICK", "DRAW_PICK", "ENERGY_PICK");

        foreach (var character in new[] { "ironclad", "silent", "defect", "regent", "necrobinder" })
        {
            var previous = ArchetypePreferences.Get(character);
            ArchetypePreferences.Set(character, "Авто");
            try
            {
                AssertNeed(character, "защита", 25, "BLOCK_PICK", ["ATTACK", "ATTACK", "ATTACK", "ATTACK"], 1, 10, 80, catalog, metrics);
                AssertNeed(character, "быстрый урон", 15, "QUICK_PICK", ["DEFEND", "DEFEND", "DEFEND"], 1, 80, 80, catalog, metrics);
                AssertNeed(character, "масштабирование", 18, "SCALE_PICK", ["DEFEND", "DEFEND", "DEFEND", "ATTACK", "ATTACK", "ATTACK", "ATTACK"], 2, 80, 80, catalog, metrics);
                // Draw still receives a clear need bonus, but a 15th card must also pay the
                // character-specific deck-size tax introduced by the stronger bloat model.
                // 7.6: draw is a need from act 2 on; in act 1 it pushed weak draw cards (no corpus gain).
                AssertNeed(character, "добор", 10, "DRAW_PICK", Enumerable.Repeat("ATTACK", 11).Concat(Enumerable.Repeat("DEFEND", 3)).ToArray(), 2, 80, 80, catalog, metrics, floor: 20);
                var actOne = new RunContext(character, Enumerable.Repeat("ATTACK", 11).Concat(Enumerable.Repeat("DEFEND", 3)).ToArray(), [], 0, 1, 6, 80, 80, 99, null, 1m, 0, 0, 0, []);
                var early = DeckBuildScoring.Evaluate(actOne, ["DRAW_PICK"], catalog, metrics);
                if (early.Needs.Contains("добор") || early.Offers[0].Adjustments?.Any(x => x.Label == "нужен добор") == true)
                    throw new InvalidOperationException($"{character}: act 1 must not add the draw-need bonus.");
                AssertNeed(character, "энергия", 18, "ENERGY_PICK", Enumerable.Repeat("HEAVY_ATTACK", 4).Concat(Enumerable.Repeat("HEAVY_BLOCK", 10)).ToArray(), 1, 80, 80, catalog, metrics);
            }
            finally { ArchetypePreferences.Set(character, previous); }
        }
    }

    private static void AssertNeed(string character, string need, decimal minimumContext, string offer,
        IReadOnlyList<string> deck, int act, int hp, int maxHp,
        IReadOnlyDictionary<string, CardDefinition> catalog, IReadOnlyDictionary<string, EntityMetric> metrics, int floor = 1)
    {
        var context = new RunContext(character, deck, [], 0, act, floor, hp, maxHp, 99, null, 1m, 0, 0, 0, []);
        var result = DeckBuildScoring.Evaluate(context, [offer], catalog, metrics);
        if (!result.Needs.Contains(need) || result.Offers[0].Context < minimumContext)
            throw new InvalidOperationException($"{character}: scenario '{need}' failed: needs {string.Join("/", result.Needs)}, context {result.Offers[0].Context}, {result.Offers[0].Reason}");
    }

    private static void DefensiveCardWinsWhenDefenseIsNeeded()
    {
        var catalog = Cards(("STRIKE", "Удар", "Attack", 1, 6, 0, 0, 0), ("DEFEND", "Оборона", "Skill", 1, 0, 5, 0, 0), ("BLOOD_WALL", "Стена крови", "Skill", 2, 0, 14, 0, 0), ("HEAVY_BLOW", "Тяжёлый удар", "Attack", 2, 14, 0, 0, 0));
        var context = new RunContext("ironclad", ["STRIKE", "DEFEND"], [], 0, 2, 10, 40, 80, 99, null, 1m, 1, 1, 0, []);
        var advice = DeckBuildScoring.Evaluate(context, ["BLOOD_WALL", "HEAVY_BLOW"], catalog, Metrics("BLOOD_WALL", "HEAVY_BLOW"));
        if (advice.Offers[0].Id != "BLOOD_WALL") throw new InvalidOperationException("Defense ranking snapshot failed.");
    }

    private static void CalibratedWeightsScaleHandAdjustments()
    {
        var parsed = ScoreWeights.Parse("{\"contract\":\"score-weights-v1\",\"weights\":{\"нужна защита\":0.5,\"копия\":4,\"чужой ключ\":2,\"синергия архетипа\":1.4}}");
        if (parsed.Count != 2 || parsed["нужна защита"] != .5m || parsed["синергия архетипа"] != 1.4m)
            throw new InvalidOperationException("Score weights accepted an out-of-range or unknown weight: " + string.Join(", ", parsed));
        if (ScoreWeights.Parse("{\"contract\":\"other\",\"weights\":{\"нужна защита\":0.5}}").Count != 0)
            throw new InvalidOperationException("Score weights ignored the contract.");
        if (ScoreWeights.KeyOf("копия 3") != "копия" || ScoreWeights.KeyOf("ценность в акте 2") != "ценность в акте" || ScoreWeights.KeyOf("ваша поправка") is not null)
            throw new InvalidOperationException("Adjustment labels map to the wrong weight keys.");
        // The shipped file, when present, must parse completely and stay within bounds.
        var bundled = ScoreWeights.BundledWeights;
        if (bundled.Count != 0 && (bundled.Count != ScoreWeights.Keys.Length || bundled.Values.Any(x => x < ScoreWeights.Minimum || x > ScoreWeights.Maximum)))
            throw new InvalidOperationException("Bundled score weights are incomplete or out of bounds.");

        var catalog = Cards(("STRIKE", "Удар", "Attack", 1, 6, 0, 0, 0), ("DEFEND", "Оборона", "Skill", 1, 0, 5, 0, 0), ("BLOOD_WALL", "Стена крови", "Skill", 2, 0, 14, 0, 0));
        var context = new RunContext("ironclad", ["STRIKE", "DEFEND"], [], 0, 2, 10, 40, 80, 99, null, 1m, 1, 1, 0, []);
        decimal Need(OfferScore score, bool raw) => (raw ? score.RawAdjustments! : score.Adjustments!).Where(x => x.Label == "нужна защита").Sum(x => x.Value);
        try
        {
            ScoreWeights.Override = new Dictionary<string, decimal> { ["нужна защита"] = .5m };
            var halved = DeckBuildScoring.Evaluate(context, ["BLOOD_WALL"], catalog, Metrics("BLOOD_WALL")).Offers[0];
            ScoreWeights.Override = new Dictionary<string, decimal> { ["нужна защита"] = 0m };
            var removed = DeckBuildScoring.Evaluate(context, ["BLOOD_WALL"], catalog, Metrics("BLOOD_WALL")).Offers[0];
            ScoreWeights.Override = null;
            var hand = DeckBuildScoring.Evaluate(context, ["BLOOD_WALL"], catalog, Metrics("BLOOD_WALL")).Offers[0];
            if (Need(halved, true) != 25m || Need(hand, true) != 25m)
                throw new InvalidOperationException("Raw adjustments must keep the hand value for calibration.");
            if (Math.Abs(halved.Context - (hand.Context - 12.5m)) > .001m || removed.Adjustments!.Any(x => x.Label == "нужна защита"))
                throw new InvalidOperationException($"Weights did not scale the adjustment: hand {hand.Context}, halved {halved.Context}.");
            if (!(hand.Final > halved.Final && halved.Final > removed.Final))
                throw new InvalidOperationException("A smaller weight must lower the final score.");
        }
        finally { ScoreWeights.Override = null; }
    }

    private static void CoopAdviceUsesTeammateDecks()
    {
        CardDefinition C(string id, string type, string text, int damage = 0, int block = 0, string target = "Self", bool multiplayer = false) =>
            new(id, id, "ironclad", type, 1, damage, block, 0, 0, "common", text, new HashSet<string>(), null, null, target, multiplayer);
        var list = new[]
        {
            C("STRIKE_IRONCLAD", "Attack", "", damage: 6), C("DEFEND_IRONCLAD", "Skill", "", block: 5),
            C("LIFT", "Skill", "Дает другому игроку 11 защиты.", target: "AnyAlly", multiplayer: true),
            C("COORDINATE", "Skill", "Дает другому игроку 5 силы на этот ход.", target: "AnyAlly", multiplayer: true),
            C("FLANKING", "Skill", "В этом ходу враг получает в 2 раза больше урона от атак других игроков.", target: "AnyEnemy", multiplayer: true),
            C("INFLAME", "Power", "Сила +2."), C("DEMON_FORM", "Power", "В начале хода: Сила +2."),
            C("SPOT_WEAKNESS", "Skill", "Если враг атакует: Сила +3."),
            C("CLEAVE", "Attack", "", damage: 8), C("CARNAGE", "Attack", "", damage: 20), C("UPPERCUT", "Attack", "", damage: 13)
        };
        var catalog = list.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        var deck = new[] { "STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "DEFEND_IRONCLAD", "DEFEND_IRONCLAD" };
        var solo = new RunContext("ironclad", deck, [], 0, 2, 20, 60, 80, 99, null, 1m, 2, 2, 0, []);
        var offered = new[] { "LIFT", "COORDINATE", "FLANKING", "SPOT_WEAKNESS" };
        var metrics = Metrics(offered);
        IReadOnlyDictionary<string, decimal> TeamPart(RunContext context) => DeckBuildScoring.Evaluate(context, offered, catalog, metrics).Offers
            .ToDictionary(x => x.Id, x => (x.RawAdjustments ?? []).Where(a => ScoreExplanation.GroupOf(a.Label) == "Команда").Sum(a => a.Value), StringComparer.OrdinalIgnoreCase);
        var none = TeamPart(solo);
        if (none.Values.Any(x => x != 0)) throw new InvalidOperationException("Team adjustments appeared in single player.");

        // A wounded attacker with the same character, building Strength.
        var attacker = new TeammateDeck("ironclad", ["STRIKE_IRONCLAD", "CLEAVE", "CARNAGE", "UPPERCUT", "INFLAME", "DEMON_FORM"], 20, 80);
        var team = TeamPart(solo with { PlayerCount = 2, Teammates = [attacker] });
        if (team["LIFT"] != TeamAdvisor.ProtectBonus || team["COORDINATE"] != TeamAdvisor.EmpowerBonus ||
            team["FLANKING"] != TeamAdvisor.ComboBonus || team["SPOT_WEAKNESS"] != TeamAdvisor.OverlapPenalty)
            throw new InvalidOperationException("Co-op adjustments are wrong: " + string.Join(", ", team.Select(x => $"{x.Key}={x.Value}")));

        // A healthy defender of another character: nobody to protect, empower or copy.
        var defender = new TeammateDeck("silent", ["DEFEND_IRONCLAD", "LIFT", "LIFT", "DEFEND_IRONCLAD"], 70, 70);
        var calm = TeamPart(solo with { PlayerCount = 2, Teammates = [defender with { Cards = ["DEFEND_IRONCLAD", "DEFEND_IRONCLAD", "LIFT", "COORDINATE"] }] });
        if (calm["LIFT"] != 0 || calm["COORDINATE"] != 0 || calm["FLANKING"] != 0 || calm["SPOT_WEAKNESS"] != 0)
            throw new InvalidOperationException("Co-op adjustments fired without a reason: " + string.Join(", ", calm.Select(x => $"{x.Key}={x.Value}")));

        // Overlap only between the same characters: another class does not compete for these cards.
        TeammateProfile Mate(string character) => new(character, 10, 90, false, false, false, ["Сила"]);
        bool Strength(string archetype) => archetype == "Сила";
        if (!TeamAdvisor.Adjust(catalog["SPOT_WEAKNESS"], "ironclad", [], [Mate("ironclad")], Strength).Any(x => x.Label == "архетип напарника") ||
            TeamAdvisor.Adjust(catalog["SPOT_WEAKNESS"], "ironclad", [], [Mate("silent")], Strength).Count != 0 ||
            TeamAdvisor.Adjust(catalog["SPOT_WEAKNESS"], "ironclad", ["Сила"], [Mate("ironclad")], Strength).Count != 0)
            throw new InvalidOperationException("Archetype overlap ignores the character or the player's own engine.");

        var profile = TeamAdvisor.Profile(attacker, catalog, 2, 20);
        var summary = TeamAdvisor.Summary([profile]);
        if (!profile.Fragile || !profile.Attacker || !profile.Archetypes.Contains("Сила") || !summary.Contains("Латоносец"))
            throw new InvalidOperationException("Teammate profile is wrong: " + summary);
        var english = ModLocalization.Translate(summary, AdvisorLanguage.English);
        if (english.Any(ch => ch is >= 'А' and <= 'я' or 'ё' or 'Ё'))
            throw new InvalidOperationException("Team summary is not translated: " + english);
    }

    private static void RussianCatalogMatchesArchetypes()
    {
        // Real rows of the Russian Spire Codex catalogue (6.22 found no Strength, Exhaust or Frost card).
        const string json = """
[{"id": "INFLAME", "name": "Воспламенение", "description": "Дает 2 [gold]силы[/gold].", "type_key": "Power", "cost": 1, "color": "ironclad", "rarity_key": "Uncommon", "vars": {"StrengthPower": 2, "Strength": 2}, "powers_applied": [{"power": "Сила", "power_key": "Strength", "amount": 2}]}, {"id": "FEEL_NO_PAIN", "name": "Обезболивание", "description": "Дает 3 [gold]защиты[/gold], когда [gold]сжигается[/gold] карта.", "type_key": "Power", "cost": 1, "color": "ironclad", "rarity_key": "Uncommon", "vars": {"Power": 3}}, {"id": "GLACIER", "name": "Ледник", "description": "Дает 6 [gold]защиты[/gold].\n[gold]Заряжает[/gold] 2 [gold]сферы льда[/gold].", "type_key": "Skill", "cost": 2, "color": "defect", "rarity_key": "Uncommon", "vars": {"Block": 6}}, {"id": "BEAT_INTO_SHAPE", "name": "Молот и наковальня", "description": "Наносит 5 урона.\n[gold]Закаляет[/gold] X.\n[gold]Закаляет[/gold] на 5 больше за каждый второй ваш удар по врагу в этом ходу.", "type_key": "Attack", "cost": 1, "color": "regent", "rarity_key": "Rare", "vars": {"Damage": 5, "CalculationBase": 5, "CalculationExtra": 5}}, {"id": "END_OF_DAYS", "name": "Конец света", "description": "Накладывает 29 [gold]злого рока[/gold] на ВСЕХ врагов.\nУбивает врагов, чей [gold]злой рок[/gold] не ниже их ОЗ.", "type_key": "Skill", "cost": 3, "color": "necrobinder", "rarity_key": "Rare", "vars": {"DoomPower": 29, "Doom": 29}, "powers_applied": [{"power": "Злой рок", "power_key": "Doom", "amount": 29}]}, {"id": "GATHER_LIGHT", "name": "Концентрация света", "description": "Дает 8 [gold]защиты[/gold].\nДает [star:1].", "type_key": "Skill", "cost": 1, "color": "regent", "rarity_key": "Common", "vars": {"Block": 8, "Stars": 1}}, {"id": "ARMAMENTS", "name": "Снаряжение", "description": "Дает 5 [gold]защиты[/gold].\n[gold]Улучшает[/gold] выбранную в [gold]руке[/gold] карту.", "type_key": "Skill", "cost": 1, "color": "ironclad", "rarity_key": "Common", "vars": {"Block": 5}}, {"id": "OFFERING", "name": "Подношение", "description": "Вы теряете 6 ОЗ.\nДает [energy:2].\nВы добираете 3 карты.", "type_key": "Skill", "cost": 0, "color": "ironclad", "rarity_key": "Rare", "vars": {"HpLoss": 6, "Energy": 2, "Cards": 3}, "keywords_key": ["Exhaust"]}]
""";
        var catalog = BuildAdvisor.Data.CardCatalogClient.Parse(json);
        CardDefinition Get(string id) => catalog[id];
        var expected = new (string Id, string Archetype)[]
        {
            ("INFLAME", "Сила"), ("FEEL_NO_PAIN", "Истощение"), ("GLACIER", "Мороз"), ("BEAT_INTO_SHAPE", "Кузня"),
            ("END_OF_DAYS", "Гибель"), ("GATHER_LIGHT", "Звёзды"), ("OFFERING", "Саморанение")
        };
        foreach (var (id, archetype) in expected)
            if (!DeckBuildScoring.CardMatchesArchetype(Get(id), archetype))
                throw new InvalidOperationException($"{id} is not recognised as {archetype}: {Get(id).Description} | {Get(id).Signals}");
        // Description-only matching (no signals) still works for the Russian wording.
        if (!DeckBuildScoring.CardMatchesArchetype(Get("INFLAME") with { Signals = "" }, "Сила") ||
            !DeckBuildScoring.CardMatchesArchetype(Get("FEEL_NO_PAIN") with { Signals = "" }, "Истощение"))
            throw new InvalidOperationException("Russian archetype words are not matched without signals.");
        // «выбранную» is not «рана», an upgrade card is not a Strength or Frost card.
        if (DeckBuildScoring.CardMatchesArchetype(Get("ARMAMENTS"), "Саморанение") || DeckBuildScoring.CardMatchesArchetype(Get("ARMAMENTS"), "Сила") ||
            DeckBuildScoring.CardMatchesArchetype(Get("INFLAME"), "Мороз"))
            throw new InvalidOperationException("Archetype matcher over-matches Russian text.");
        if (!Get("INFLAME").Signals.Contains("STRENGTH") || !Get("END_OF_DAYS").Signals.Contains("DOOM"))
            throw new InvalidOperationException("Card signals are not parsed: " + Get("INFLAME").Signals);
    }

    private static void PanelSummaryAndTierColours()
    {
        OfferScore Offer(string id, decimal final, decimal? lift, int samples) => new(id, id, final, final, 0m, "атака", "", .9m, CommunityLift: lift, LiftSamples: samples);
        var take = AdviceSummaries.ForCards(new BuildAssessment("", ["защита"], ["Сила"], 1m, 20, [Offer("BASH", 66m, 1.2m, 4000), Offer("CLASH", 81m, 6m, 5000), Offer("FLEX", 40m, -.5m, 3000)]))!;
        if (!take.Positive || take.Verdict != "Возьмите CLASH" || take.Rows.Count != 3 || take.Rows[0].Name != "CLASH" || !take.Rows[0].Best ||
            take.Rows[0].Tier != "A" || take.Rows[2].Tier != "D" || take.Rows.Skip(1).Any(x => x.Best) || !take.Chips.Contains("нужно: защита") || !take.Chips.Contains("архетип: Сила"))
            throw new InvalidOperationException("Card summary is wrong: " + take.Verdict + " " + string.Join(",", take.Rows.Select(x => x.Name + x.Tier + x.Best)));
        var skip = AdviceSummaries.ForCards(new BuildAssessment("", ["синергия/качество"], [], 1m, 60, [Offer("FLEX", 40m, -.5m, 3000)]))!;
        if (skip.Positive || skip.Verdict != "Лучше пропустить" || skip.Chips.Count != 0)
            throw new InvalidOperationException("Skip summary is wrong: " + skip.Verdict);
        if (AdviceSummaries.ForCards(new BuildAssessment("", [], [], 1m, 0, [])) is not null || AdviceSummaries.ForChoice("Реликвия", []) is not null)
            throw new InvalidOperationException("An empty screen produced a summary.");
        var shop = AdviceSummaries.ForChoice("Лучшая покупка", [Offer("A1", 50m, null, 0), Offer("B2", 79m, null, 0)], "Золото: 120")!;
        foreach (var text in new[] { take.Verdict + " " + take.Detail + " " + string.Join(" ", take.Chips), skip.Verdict + " " + skip.Detail, shop.Verdict + " " + shop.Detail + " Подробный разбор" })
        {
            var english = ModLocalization.Translate(text, AdvisorLanguage.English);
            if (english.Any(ch => ch is >= 'А' and <= 'я' or 'ё' or 'Ё')) throw new InvalidOperationException("Summary is not translated: " + english);
        }
        // Every tier ribbon is readable: dark ink on its tint at 7:1 or better, and the five tints differ.
        foreach (var tier in new[] { "S", "A", "B", "C", "D" })
        {
            var (fill, ink, _) = BuildAdvisor.UI.AdvisorTheme.TierColors(tier);
            if (BuildAdvisor.UI.AdvisorTheme.Contrast(fill, ink) < 7) throw new InvalidOperationException($"Tier {tier} ribbon contrast is too low.");
        }
        if (new[] { "S", "A", "B", "C", "D" }.Select(t => BuildAdvisor.UI.AdvisorTheme.TierColors(t).Fill).Distinct().Count() != 5)
            throw new InvalidOperationException("Tier ribbons share a colour.");
    }

    private static void ExpensiveDeckValuesEnergy()
    {
        var catalog = Cards(("HEAVY_A", "Тяжёлая атака", "Attack", 3, 18, 0, 0, 0), ("HEAVY_B", "Тяжёлый талант", "Power", 2, 0, 0, 0, 0), ("ENERGY_CARD", "Энергия", "Skill", 1, 0, 0, 0, 1));
        var context = new RunContext("ironclad", ["HEAVY_A", "HEAVY_B"], [], 0, 2, 10, 70, 80, 99, null, 2.5m, 1, 0, 1, []);
        var advice = DeckBuildScoring.Evaluate(context, ["ENERGY_CARD"], catalog, Metrics("ENERGY_CARD"));
        if (advice.Offers[0].Context < 28) throw new InvalidOperationException("Energy ranking snapshot failed.");
    }

    private static void PickCoachDoesNotReplaceCommunityScore()
    {
        var catalog = Cards(("GOOD_CARD", "Хорошая карта", "Attack", 1, 8, 0, 0, 0));
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase) { ["GOOD_CARD"] = new EntityMetric("GOOD_CARD", "Хорошая карта", .2m, .69m, 1000) };
        var coach = new Dictionary<string, CoachOffer>(StringComparer.OrdinalIgnoreCase) { ["GOOD_CARD"] = new CoachOffer("GOOD_CARD", "Хорошая карта", 4m, 3m) };
        var context = new RunContext("ironclad", [], [], 0, 1, 1, 80, 80, 99, null, 1m, 0, 0, 0, []);
        var score = DeckBuildScoring.Evaluate(context, ["GOOD_CARD"], catalog, metrics, coach).Offers[0];
        if (score.Community < 68 || score.Final < 68) throw new InvalidOperationException("Pick Coach replaced community baseline.");
    }

    private static void DeckSizeAndDuplicatesAreAccountedFor()
    {
        var filler = Card("REGRESSION_DUPLICATE", "Skill");
        var other = Card("REGRESSION_OTHER", "Skill");
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["REGRESSION_DUPLICATE"] = filler,
            ["REGRESSION_OTHER"] = other
        };
        var deck = Enumerable.Repeat("REGRESSION_DUPLICATE", 2).Concat(Enumerable.Repeat("REGRESSION_OTHER", 20)).ToArray();
        var context = new RunContext("regression", deck, [], 0, 1, 1, 80, 80, 99, null, 1m, 0, 22, 0, []);
        var score = DeckBuildScoring.Evaluate(context, ["REGRESSION_DUPLICATE"], catalog, Metrics("REGRESSION_DUPLICATE")).Offers[0];
        if (score.Context > -4m || !score.Reason.Contains("копия 3", StringComparison.Ordinal) || !score.Reason.Contains("размер колоды", StringComparison.Ordinal))
            throw new InvalidOperationException("Deck-size or duplicate model failed.");

        var stackable = new CardDefinition("PERFECTED_STRIKE", "Идеальный удар", "ironclad", "Attack", 2, 6, 0, 0, 0, "common", "Урон за каждую копию.", new HashSet<string>(), null);
        if (!CardSemanticTags.IsNaturallyRepeatable(stackable))
            throw new InvalidOperationException("Stackable duplicate detection failed.");
    }

    private static void CompoundBloatPenaltyGrowsByAct()
    {
        var duplicate = Card("REGRESSION_DUPLICATE", "Skill");
        var other = Card("REGRESSION_OTHER", "Skill");
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["REGRESSION_DUPLICATE"] = duplicate,
            ["REGRESSION_OTHER"] = other
        };
        var deck = Enumerable.Repeat("REGRESSION_DUPLICATE", 2).Concat(Enumerable.Repeat("REGRESSION_OTHER", 28)).ToArray();
        var early = new RunContext("regression", deck, [], 0, 1, 10, 80, 80, 99, null, 1m, 0, 30, 0, []);
        var late = early with { Act = 3, Floor = 40 };
        var earlyScore = DeckBuildScoring.Evaluate(early, ["REGRESSION_DUPLICATE"], catalog, Metrics("REGRESSION_DUPLICATE")).Offers[0];
        var lateScore = DeckBuildScoring.Evaluate(late, ["REGRESSION_DUPLICATE"], catalog, Metrics("REGRESSION_DUPLICATE")).Offers[0];
        if (lateScore.Context >= earlyScore.Context - 15m || !lateScore.Reason.Contains("усиливают друг друга", StringComparison.Ordinal))
            throw new InvalidOperationException($"Compound bloat penalty failed: early {earlyScore.Context:F1}, late {lateScore.Context:F1}.");
    }

    private static void LearnedChoiceAdjustmentIsBounded()
    {
        var values = DeckBuildScoring.CenteredChoiceAdjustments(new decimal?[] { .60m, .20m, null });
        if (values.Length != 3 || values.Any(x => Math.Abs(x) > 10m) || values[0] <= 0m || values[1] >= 0m)
            throw new InvalidOperationException("Learned choice adjustment is unbounded or lost its direction.");
        if (DeckBuildScoring.CenteredChoiceAdjustments(new decimal?[] { null, null }).Any(x => x != 0m))
            throw new InvalidOperationException("Missing learned context changed the score.");
    }

    // 7.1: auto-pick does what the panel says. 7.0 acted only on score ≥ 90 with a 20-point lead
    // and almost never picked; a "better skip" verdict did nothing at all.
    private static void AutoPickFollowsTheVerdict()
    {
        var clear = new BuildAssessment("", [], [], 1m, 8, [
            new OfferScore("BEST", "Best", 94m, 80m, 14m, "attack", "", .8m),
            new OfferScore("OTHER", "Other", 70m, 68m, 2m, "", "", .8m)]);
        var good = clear with { Offers = [clear.Offers[0] with { Final = 72m, Community = 70m }, clear.Offers[1] with { Final = 60m, Community = 60m }] };
        var weak = clear with { Offers = [clear.Offers[0] with { Final = 22m, Community = 22m }, clear.Offers[1] with { Final = 18m, Community = 18m }] };
        var take = AutoPickSettings.Decide(clear);
        if (take.Action != AutoPickAction.Take || take.Card?.Id != "BEST")
            throw new InvalidOperationException("Auto-pick did not take the clear winner.");
        if (AutoPickSettings.Decide(good) is not { Action: AutoPickAction.Take, Card.Id: "BEST" })
            throw new InvalidOperationException("Auto-pick ignored a card the panel says to take (the 7.0 gate).");
        if (AutoPickSettings.Decide(weak).Action != AutoPickAction.Skip || TakeSkipModel.Evaluate(weak).Take)
            throw new InvalidOperationException("Auto-pick did not skip when the panel says \"better skip\".");
        if (AutoPickSettings.Decide(clear with { Offers = [] }).Action != AutoPickAction.None)
            throw new InvalidOperationException("Auto-pick acted on an unread reward.");
        if (CardRewardPatch.SkipIndex(["Skip", "REROLL"]) != 0 || CardRewardPatch.SkipIndex(["REROLL", "Skip"]) != 1 || CardRewardPatch.SkipIndex(["REROLL"]) != -1)
            throw new InvalidOperationException("The Skip button is not found among the reward alternatives.");
        var skipText = AdviceSummaries.SkipExplanation(TakeSkipModel.Evaluate(weak)) + AdviceSummaries.SkipExplanation(TakeSkipModel.Evaluate(clear));
        if (!skipText.Contains("Совет: пропустить") || !skipText.Contains("Пропуск хуже: лучшая карта Best"))
            throw new InvalidOperationException("Skip ribbon text is wrong: " + skipText);
        if (HasCyrillic(ModLocalization.Translate(skipText + "пропуск · -1.0 п.п." + "★ пропуск", AdvisorLanguage.English)))
            throw new InvalidOperationException("Skip ribbon is not translated: " + ModLocalization.Translate(skipText, AdvisorLanguage.English));
    }

    // 7.1: the shop basket is data (auto-pick buys it); a high-priority removal is paid first;
    // the removal slot gets a tier.
    private static void ShopBasketAndRemovalAdvice()
    {
        (string, decimal, int)[] items = [("A", 90m, 150), ("B", 70m, 100), ("C", 60m, 60), ("D", 40m, 10)];
        var basket = ShopPlanBuilder.BasketIndices(220, items);
        if (!basket.SequenceEqual([0, 2]))
            throw new InvalidOperationException("Basket is not the best affordable set: " + string.Join(",", basket));
        if (ShopPlanBuilder.BasketIndices(0, items).Count != 0 || ShopPlanBuilder.BasketIndices(500, items).Contains(3))
            throw new InvalidOperationException("Basket bought with no gold or bought a weak item.");
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["STRIKE_IRONCLAD"] = Card("STRIKE_IRONCLAD", "Strike", "Attack", 6, "basic"),
            ["BASH"] = Card("BASH", "Bash", "Attack", 8, "basic"),
            ["ANGER"] = Card("ANGER", "Anger", "Attack", 6, "common"),
            ["CLASH"] = Card("CLASH", "Clash", "Attack", 14, "common"),
            ["INJURY"] = Card("INJURY", "Injury", "Curse", 0, "curse"),
        };
        static CardDefinition Card(string id, string name, string type, int damage, string rarity) =>
            new(id, name, "ironclad", type, 1, damage, 0, 0, 0, rarity, "", new HashSet<string>(), null);
        RunContext Deck(params string[] cards) => new("ironclad", cards, [], 0, 1, 6, 60, 80, 300, null, 1m, 5, 0, 0, []);
        var starters = Deck("STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "BASH", "ANGER", "CLASH");
        var cursed = Deck("STRIKE_IRONCLAD", "BASH", "ANGER", "CLASH", "ANGER", "INJURY");
        var clean = Deck("BASH", "ANGER", "CLASH");
        var a = DeckActionPlanner.Removal(starters, catalog); var b = DeckActionPlanner.Removal(cursed, catalog); var c = DeckActionPlanner.Removal(clean, catalog);
        if (a.Target != "Strike" || a.Tier is not ("A" or "B") || b.Tier != "S" || b.Target != "Injury" || c.Target is not null || c.Tier != "D")
            throw new InvalidOperationException($"Removal advice is wrong: {a} / {b} / {c}");
        if (ShopPlanBuilder.BasketBudget(300, b, 75) != 225 || ShopPlanBuilder.BasketBudget(300, c, 75) != 300 || ShopPlanBuilder.BasketBudget(50, b, 75) != 50)
            throw new InvalidOperationException("High-priority removal is not reserved from the basket budget.");
        if (DeckActionPlanner.RemovalTargets(cursed.Cards, catalog) != 2 || DeckActionPlanner.RemovalTargets(clean.Cards, catalog) != 0)
            throw new InvalidOperationException("Cook removal targets are miscounted.");
        var english = ModLocalization.Translate(string.Join("\n", a.Reason, b.Reason, c.Reason, "★ S · удалить", "D · удалить", "Удаление карты: Strike", "нет цели",
            "Удаление (S): Injury — " + b.Reason + " · цена 75.", "Оптимальная корзина по текущей модели: A · 150/300 золота · останется 150 (из них 75 — на удаление).",
            "Корзина: нет уверенной покупки с прочитанной ценой в текущий бюджет. 75 золота отложено на удаление."), AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Removal text is not translated: " + english);
    }

    // 7.3.2: Eternal cards cannot be removed. From ascension 5 every deck holds Ascender's Bane
    // (a curse with the Eternal keyword): the plan, the shop ribbon and the basket budget kept
    // sending the player to a shop to remove it.
    private static void EternalCardsAreNotRemovalTargets()
    {
        static CardDefinition Card(string id, string name, string type, string rarity, string signals = "") =>
            new(id, name, "ironclad", type, 1, type == "Attack" ? 6 : 0, 0, 0, 0, rarity, "", new HashSet<string>(), null, Signals: signals);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["ASCENDERS_BANE"] = Card("ASCENDERS_BANE", "Ascender's Bane", "Curse", "curse", "ETHEREAL UNPLAYABLE ETERNAL"),
            ["INJURY"] = Card("INJURY", "Injury", "Curse", "curse", "UNPLAYABLE"),
            ["ETERNAL_ARMOR"] = Card("ETERNAL_ARMOR", "Eternal Armor", "Power", "rare", "PLATINGPOWER"),
            ["STRIKE_IRONCLAD"] = Card("STRIKE_IRONCLAD", "Strike", "Attack", "basic"),
            ["ANGER"] = Card("ANGER", "Anger", "Attack", "common"),
        };
        RunContext Deck(params string[] cards) => new("ironclad", cards, [], 5, 1, 6, 60, 80, 300, null, 1m, 5, 0, 0, []);
        if (!CardTaxonomy.IsEternal(catalog["ASCENDERS_BANE"]) || CardTaxonomy.IsEternal(catalog["INJURY"]) || CardTaxonomy.IsEternal(catalog["ETERNAL_ARMOR"]))
            throw new InvalidOperationException("The Eternal keyword is read wrongly.");
        var onlyBane = DeckActionPlanner.Removal(Deck("ASCENDERS_BANE", "ANGER", "ANGER", "ETERNAL_ARMOR"), catalog);
        if (onlyBane.Target is not null || onlyBane.Tier != "D" || ShopPlanBuilder.BasketBudget(300, onlyBane, 75) != 300)
            throw new InvalidOperationException("An Eternal curse is advised for removal: " + onlyBane);
        var withInjury = DeckActionPlanner.Removal(Deck("ASCENDERS_BANE", "INJURY", "ANGER"), catalog);
        if (withInjury.Target != "Injury" || withInjury.Tier != "S")
            throw new InvalidOperationException("A removable curse next to an Eternal one is not the target: " + withInjury);
        var starters = DeckActionPlanner.Removal(Deck("ASCENDERS_BANE", "STRIKE_IRONCLAD", "ANGER", "ANGER", "ANGER", "ANGER"), catalog);
        if (starters.Target != "Strike" || starters.Tier == "S")
            throw new InvalidOperationException("With only an Eternal curse the starter card is the target: " + starters);
        if (DeckActionPlanner.RemovalTargets(["ASCENDERS_BANE", "ANGER"], catalog) != 0 || DeckActionPlanner.RemovalTargets(["ASCENDERS_BANE", "INJURY"], catalog) != 1)
            throw new InvalidOperationException("Cook counts an Eternal curse as removable.");
        var assessment = new BuildAssessment("", [], [], 1m, 20, []);
        var plan = DeckActionPlanner.Create(Deck("ASCENDERS_BANE", "ANGER", "ANGER"), assessment, catalog);
        if (plan.Contains("Ascender") || !plan.Contains("удалить: нет очевидной цели") || plan.Contains("сохранять золото на удаление"))
            throw new InvalidOperationException("The plan still sends the player to remove an Eternal card: " + plan);
        // The keyword reaches Signals from the catalogue row.
        var parsed = CardCatalogClient.Parse("""[{"id":"ASCENDERS_BANE","name":"Ascender's Bane","type":"Curse","rarity":"Curse","color":"curse","keywords_key":["Ethereal","Unplayable","Eternal"]}]""");
        if (!parsed.TryGetValue("ASCENDERS_BANE", out var bane) || !CardTaxonomy.IsEternal(bane))
            throw new InvalidOperationException("The catalogue row does not mark Ascender's Bane as Eternal.");
    }

    // 7.1: relic campfire options (Shovel, Girya, Meat Cleaver, Pael's Growth, Byrdonis Egg,
    // Pumpkin Candle, co-op Mend), rest rewards (Dream Catcher …) and Miniature Tent.
    private static void CampfireRelicOptions()
    {
        RunContext At(int hp, int act = 1, params string[] relics) => new("ironclad", [], relics, 0, act, 10, hp, 80, 99, null, 1m, 10, 0, 0, [])
            { Route = new RouteSnapshot("rest_site", [new RouteOption(["monster"])]) };
        (string, decimal)? upgrade = ("Bash", 8m);
        var dig = CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "DIG"], 24m, .2m, upgrade);
        if (dig.Recommended != "DIG" || !dig.Text.Contains("копать")) throw new InvalidOperationException("Shovel dig is not advised at healthy HP: " + dig.Text);
        if (CampfireAdvisor.Advise(At(20), ["HEAL", "SMITH", "DIG"], 24m, .6m, upgrade).Recommended != "HEAL")
            throw new InvalidOperationException("Dig beat a rest at a third of HP.");
        if (CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "LIFT"], 24m, .2m, upgrade, null, new(GiryaLifts: 0)).Recommended != "LIFT" ||
            CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "LIFT"], 24m, .2m, upgrade, null, new(GiryaLifts: 3)).Recommended == "LIFT")
            throw new InvalidOperationException("Girya lift ignores its remaining lifts.");
        if (CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "COOK"], 24m, .2m, upgrade, null, new(RemovalTargets: 2)).Recommended != "COOK" ||
            CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "COOK"], 24m, .2m, upgrade, null, new(RemovalTargets: 0)).Recommended == "COOK")
            throw new InvalidOperationException("Cook ignores whether the deck has cards worth removing.");
        // v0.111.1: Meat Cleaver's Cook gives +5 max HP (was +9).
        var cook = CampfireAdvisor.Advise(At(70), ["COOK"], null, null, null, null, new(RemovalTargets: 2)).Text;
        if (!cook.Contains("+5 к макс. HP") || cook.Contains("+9 к макс. HP"))
            throw new InvalidOperationException("Cook must state the v0.111.1 max HP gain: " + cook);
        if (CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "CLONE"], 24m, .2m, upgrade, null, new(CloneCards: 0)).Recommended == "CLONE" ||
            CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "KINDLE"], 24m, .2m, upgrade, null, new(KindleLeft: 4)).Recommended == "KINDLE" ||
            CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "KINDLE"], 24m, .2m, upgrade, null, new(KindleLeft: 0)).Recommended != "KINDLE")
            throw new InvalidOperationException("Clone/Kindle values ignore the relic state.");
        if (CampfireAdvisor.Advise(At(70), ["HEAL", "SMITH", "MEND"], 24m, .2m, upgrade, null, new(WeakestTeammateHp: .2m)).Recommended != "MEND")
            throw new InvalidOperationException("Mend does not save a teammate at 20% HP.");
        // Dream Catcher, Tiny Mailbox and Stone Humidifier make a full-HP rest worth taking.
        if (CampfireAdvisor.Advise(At(80), ["HEAL", "SMITH"], 24m, .2m, ("Bash", 6m)).Recommended != "SMITH" ||
            CampfireAdvisor.Advise(At(80, 1, "DREAM_CATCHER", "TINY_MAILBOX"), ["HEAL", "SMITH"], 24m, .2m, ("Bash", 6m)).Recommended != "HEAL")
            throw new InvalidOperationException("Rest rewards from relics are ignored.");
        var tent = CampfireAdvisor.Advise(At(60, 1, "MINIATURE_TENT"), ["HEAL", "SMITH", "DIG"], 24m, .2m, upgrade);
        if (!tent.Text.Contains("Миниатюрная палатка") || !tent.Text.Contains("→"))
            throw new InvalidOperationException("Miniature Tent order is missing: " + tent.Text);
        var all = string.Join("\n", tent.Text, dig.Text,
            CampfireAdvisor.Advise(At(70, 3, "DREAM_CATCHER", "TINY_MAILBOX", "STONE_HUMIDIFIER"), ["HEAL", "SMITH", "LIFT", "COOK", "CLONE", "HATCH", "KINDLE", "MEND", "WHATEVER"], 24m, .2m, upgrade, null, new(1, 2, 2, 1, .5m)).Text,
            CampfireAdvisor.Advise(At(70), ["LIFT", "COOK", "CLONE", "KINDLE", "MEND"], null, null, null, null, new(3, 0, 5, 0, null)).Text,
            CampfireAdvisor.Advise(At(70), ["COOK"], null, null, null, null, new(RemovalTargets: 2)).Text);
        var english = ModLocalization.Translate(all, AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Campfire relic text is not translated: " + english);
    }

    private static void LearnedSkipModelIsAvailableAndDirectional()
    {
        var context = new RunContext("defect", Enumerable.Repeat("FILLER", 28).ToArray(), [], 10, 3, 40,
            60, 75, 99, null, 1m, 0, 0, 0, []);
        var weak = RunHistoryInsights.SkipProbability(context, ["WEAK_A", "WEAK_B", "WEAK_C"], [.05m, .08m, .10m]);
        var strong = RunHistoryInsights.SkipProbability(context, ["GOOD_A", "GOOD_B", "GOOD_C"], [.55m, .60m, .50m]);
        if (weak is null || strong is null || RunHistoryInsights.SkipThreshold <= 0m || RunHistoryInsights.SkipThreshold >= 1m || weak <= strong)
            throw new InvalidOperationException($"Learned skip model is missing or non-directional: weak={weak}, strong={strong}.");
    }

    private static void BossThreatRefinesInsteadOfDominating()
    {
        var aoe = new CardDefinition("AOE", "Вихрь", "ironclad", "Attack", 1, 7, 0, 0, 0, "common", "Deal damage to ALL ENEMIES.", new HashSet<string>(), null);
        var single = aoe with { Id = "SINGLE", Name = "Удар", Description = "Deal damage." };
        var threat = EncounterThreatModel.Assess(new RunContext("ironclad", [], [], 0, 1, 8, 80, 80, 99, "THE_KIN_BOSS", 1m, 0, 0, 0, []));
        var delta = EncounterThreatModel.Adjustment(aoe, threat) - EncounterThreatModel.Adjustment(single, threat);
        if (delta <= 0m || delta > 6m || !threat.Priorities.Contains("массовый урон"))
            throw new InvalidOperationException("Boss threat model is missing or too strong.");
    }

    private static void SegmentRiskIsCalibratedAndDirectional()
    {
        var safe = new RunContext("defect", Enumerable.Repeat("CARD", 18).ToArray(), Enumerable.Repeat("RELIC", 7).ToArray(), 0, 1, 8, 70, 75, 150, null, 1m, 4, 10, 1, [])
        { Route = new RouteSnapshot("rest_site", [new RouteOption(["shop", "rest_site", "monster"])]) };
        var danger = safe with { Hp = 15, Ascension = 10, Route = new RouteSnapshot("monster", [new RouteOption(["elite", "monster", "elite"])]) };
        var safeRisk = SegmentRiskModel.Assess(safe); var dangerRisk = SegmentRiskModel.Assess(danger);
        if (!safeRisk.IsAvailable || !dangerRisk.IsAvailable || dangerRisk.Probability <= safeRisk.Probability ||
            dangerRisk.Low < 0m || dangerRisk.High > 1m || dangerRisk.Low > dangerRisk.High)
            throw new InvalidOperationException($"Segment-risk model unavailable or non-directional: safe={safeRisk.Probability}, danger={dangerRisk.Probability}.");
    }

    private static void ActionPlanExplainsAlternatives()
    {
        var strike = new CardDefinition("STRIKE", "Удар", "ironclad", "Attack", 1, 6, 0, 0, 0, "basic", "", new HashSet<string>(), null);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["STRIKE"] = strike };
        var context = new RunContext("ironclad", Enumerable.Repeat("STRIKE", 6).ToArray(), [], 0, 1, 5, 80, 80, 90, null, 1m, 6, 0, 0, []);
        var assessment = new BuildAssessment("", [], [], 1m, 60, [new OfferScore("STRIKE", "Удар", 62m, 60m, 2m, "атака", "", .8m)]);
        var plan = DeckActionPlanner.Create(context, assessment, catalog);
        if (!plan.Contains("пропустить", StringComparison.Ordinal) || !plan.Contains("удалить: Удар", StringComparison.Ordinal) || !plan.Contains("Уверенность", StringComparison.Ordinal))
            throw new InvalidOperationException("Unified action plan omitted an alternative.");
    }

    private static void UpgradePlanRejectsAlreadyUpgradedCards()
    {
        var power = new CardDefinition("POWER", "Power", "defect", "Power", 1, 0, 0, 0, 0, "rare", "", new HashSet<string>(), null);
        var skill = new CardDefinition("SKILL", "Skill", "defect", "Skill", 1, 0, 5, 1, 0, "uncommon", "", new HashSet<string>(), null);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["POWER"] = power, ["SKILL"] = skill };
        var context = new RunContext("defect", ["POWER", "SKILL"], [], 0, 2, 20, 60, 70, 100, null, 1m, 0, 1, 1, [])
        {
            CardStates = [new("POWER", 1, 1), new("SKILL", 0, 1)]
        };
        var assessment = new BuildAssessment("", [], [], 1m, 50, []);
        var plan = DeckActionPlanner.Create(context, assessment, catalog);
        if (!plan.Contains("улучшить: Skill", StringComparison.Ordinal) || plan.Contains("улучшить: Power", StringComparison.Ordinal))
            throw new InvalidOperationException("Upgrade planner recommended an already upgraded card: " + plan);

        var allUpgraded = context with { CardStates = [new("POWER", 1, 1), new("SKILL", 1, 1)] };
        var exhausted = DeckActionPlanner.Create(allUpgraded, assessment, catalog);
        if (!exhausted.Contains("улучшить: решать по ближайшему бою", StringComparison.Ordinal))
            throw new InvalidOperationException("Upgrade planner did not reject all upgraded cards: " + exhausted);
    }

    private static void ShopBadgesStayAboveTheirSlots()
    {
        // Slot-local placement: centred above the clickable area, whatever row the slot is in.
        var above = BuildAdvisor.UI.AttachedBadges.Above(new Godot.Vector2(150, 40), new Godot.Vector2(120, 34), 6f);
        if (Math.Abs(above.X - 90f) > .01f || Math.Abs(above.Y - 0f) > .01f)
            throw new InvalidOperationException($"Shop badge is not centred above its slot: {above}.");
        // Reward cards are centred on the holder: the 6.24 ribbon hangs under the scaled card.
        var bottom = BuildAdvisor.UI.AttachedBadges.CardBottomCentre(new Godot.Vector2(0, 0), new Godot.Vector2(300, 422), new Godot.Vector2(.8f, .8f));
        var reward = BuildAdvisor.UI.AttachedBadges.Below(bottom, new Godot.Vector2(150, 56), 10f);
        if (Math.Abs(bottom.Y - 168.8f) > .01f || Math.Abs(reward.X + 75f) > .01f || Math.Abs(reward.Y - 178.8f) > .01f)
            throw new InvalidOperationException($"Reward ribbon does not hang under the card: {bottom}; {reward}.");
        foreach (var text in new[] { "Полезно", "Сомнительно" })
            if (ModLocalization.Translate(text, AdvisorLanguage.English).Any(ch => ch is >= 'А' and <= 'я'))
                throw new InvalidOperationException("Panel button is not translated: " + text);
    }

    private static void FrameTasksAndHoverCardsWithoutGodotVirtuals()
    {
        // Frame work runs from a task list, not _Process overrides (never called for mod classes).
        var list = new BuildAdvisor.UI.TickList();
        var runs = 0; var stopAfter = 2;
        list.Add(() => ++runs < stopAfter);
        list.Add(() => throw new InvalidOperationException("broken task"));
        var late = 0;
        list.Add(() => { list.Add(() => { late++; return true; }); return false; });
        list.Run();
        if (runs != 1 || late != 0 || list.Count != 2)
            throw new InvalidOperationException($"Frame tasks: first frame ran {runs}, late {late}, kept {list.Count}.");
        list.Run(); list.Run();
        if (runs != 2 || late != 2 || list.Count != 1)
            throw new InvalidOperationException($"Frame tasks were not dropped or added correctly: {runs}, {late}, {list.Count}.");

        // Hover card: above the badge, below it near the top edge, always inside the screen.
        var viewport = new Godot.Vector2(1920, 1080);
        var size = BuildAdvisor.UI.AttachedBadges.PopupSize("a\nb\nc");
        var above = BuildAdvisor.UI.AttachedBadges.PopupPosition(new Godot.Vector2(900, 500), new Godot.Vector2(120, 34), size, viewport);
        var below = BuildAdvisor.UI.AttachedBadges.PopupPosition(new Godot.Vector2(10, 20), new Godot.Vector2(120, 34), size, viewport);
        if (size.Y != 90 || Math.Abs(above.X - 630f) > .01f || Math.Abs(above.Y - 402f) > .01f || below.X != 8f || Math.Abs(below.Y - 62f) > .01f)
            throw new InvalidOperationException($"Hover card placement: {size}; {above}; {below}.");
    }

    private static void PooledHolderBadgesLeaveForeignScreens()
    {
        var card = new object();
        var other = new object();
        if (!BuildAdvisor.UI.AttachedBadges.StillBelongs(true, true, card, card) ||
            !BuildAdvisor.UI.AttachedBadges.StillBelongs(true, true, null, other))
            throw new InvalidOperationException("A badge on its own screen and card was removed.");
        // A pooled holder reused by a combat card choice: the badge is outside its screen.
        if (BuildAdvisor.UI.AttachedBadges.StillBelongs(true, false, null, null) ||
            BuildAdvisor.UI.AttachedBadges.StillBelongs(false, false, null, null) ||
            BuildAdvisor.UI.AttachedBadges.StillBelongs(true, true, card, other))
            throw new InvalidOperationException("A badge survived on a reused holder or another card.");
        var a = new object(); var b = new object(); var c = new object();
        var merged = BuildAdvisor.UI.AttachedBadges.Merge(new[] { a, b }, new[] { b, c, null });
        if (merged.Count != 3 || !ReferenceEquals(merged[2], c))
            throw new InvalidOperationException("A drawn card missing from the screen list is not scored.");
    }

    private static void ArchetypeSelectionResetsBetweenRuns()
    {
        ArchetypePreferences.EndRun();
        ArchetypePreferences.ObserveRun("necrobinder", 20, 24);
        ArchetypePreferences.Set("necrobinder", "Души");
        ArchetypePreferences.ObserveRun("defect", 1, 8);
        if (ArchetypePreferences.Get("defect") != "Авто") throw new InvalidOperationException("Archetype leaked between characters.");
        ArchetypePreferences.Set("defect", "Мороз");
        ArchetypePreferences.ObserveRun("defect", 15, 24);
        ArchetypePreferences.ObserveRun("defect", 1, 8);
        if (ArchetypePreferences.Get("defect") != "Авто") throw new InvalidOperationException("Archetype leaked into a restarted run.");
        ArchetypePreferences.EndRun();
    }

    private static void EveryManualArchetypeMatchesItsSignal()
    {
        var cases = new[]
        {
            ("ironclad", "Сила", "STRENGTH_CARD", "STRENGTH"), ("ironclad", "Истощение", "EXHAUST_CARD", "EXHAUST"), ("ironclad", "Блок", "BLOCK_CARD", "BLOCK"), ("ironclad", "Саморанение", "BLOOD_CARD", "BLOOD"), ("ironclad", "Уязвимость", "VULN_CARD", "VULNERABLE"),
            ("silent", "Яд", "POISON_CARD", "POISON"), ("silent", "Заточки", "SHIV_CARD", "SHIV"), ("silent", "Сброс", "DAGGER_THROW", "СБРАСЫВАЕТЕ"),
            ("defect", "Молнии", "LIGHTNING_CARD", "LIGHTNING"), ("defect", "Мороз", "FROST_CARD", "FROST"), ("defect", "Фокус", "FOCUS_CARD", "FOCUS"), ("defect", "Нулевая стоимость", "ZERO_CARD", "ZERO"),
            ("regent", "Звёзды", "STAR_CARD", "STAR"), ("regent", "Кузня", "FORGE_CARD", "FORGE"), ("regent", "Бесцветные карты", "ARSENAL", "CREATE CARD"),
            ("necrobinder", "Души", "SOUL_CARD", "SOUL"), ("necrobinder", "Гибель", "DOOM_CARD", "DOOM"), ("necrobinder", "Призыв", "SUMMON_CARD", "SUMMON")
        };
        foreach (var item in cases)
        {
            var previous = ArchetypePreferences.Get(item.Item1);
            ArchetypePreferences.Set(item.Item1, item.Item2);
            try
            {
                var card = new CardDefinition(item.Item3, item.Item3, item.Item1, "Skill", item.Item2 == "Нулевая стоимость" ? 0 : 1, 0, 0, 0, 0, "common", item.Item4, new HashSet<string>(), null);
                var catalog = new Dictionary<string, CardDefinition> { [SpireCodexMetricsClient.NormalizeId(item.Item3)] = card };
                var context = new RunContext(item.Item1, [], [], 0, 1, 1, 80, 80, 99, null, 1m, 0, 0, 0, []);
                var advice = DeckBuildScoring.Evaluate(context, [item.Item3], catalog, Metrics(item.Item3));
                var minimum = item.Item2 == "Бесцветные карты" ? 10m : 16m;
                if (advice.Offers[0].Context < minimum) throw new InvalidOperationException("Archetype snapshot failed: " + item.Item2);
            }
            finally { ArchetypePreferences.Set(item.Item1, previous); }
        }
    }

    private static void RegentColorlessEngineNeedsBothHalves()
    {
        var payoff = new CardDefinition("ARSENAL", "Арсенал", "regent", "Power", 1, 0, 0, 0, 0, "rare", "Gain Strength when a card is created.", new HashSet<string>(), null);
        var generator = new CardDefinition("SPECTRUM_SHIFT", "Спектральный сдвиг", "regent", "Power", 2, 0, 0, 1, 0, "uncommon", "Add a random Colorless card each turn.", new HashSet<string>(), null);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["ARSENAL"] = payoff, ["SPECTRUM_SHIFT"] = generator };
        var previous = ArchetypePreferences.Get("regent");
        ArchetypePreferences.Set("regent", "Бесцветные карты");
        try
        {
            var empty = new RunContext("regent", [], [], 0, 1, 5, 80, 80, 99, null, 1m, 0, 0, 0, []);
            var generatorOnly = DeckBuildScoring.Evaluate(empty, ["SPECTRUM_SHIFT"], catalog, Metrics("SPECTRUM_SHIFT")).Offers[0];
            var assembled = DeckBuildScoring.Evaluate(empty with { Cards = ["ARSENAL"] }, ["SPECTRUM_SHIFT"], catalog, Metrics("SPECTRUM_SHIFT")).Offers[0];
            if (generatorOnly.Context < 4m || generatorOnly.Context > 7m || assembled.Context < 16m)
                throw new InvalidOperationException($"Regent Colorless engine gating failed: lone {generatorOnly.Context:F1}, assembled {assembled.Context:F1}.");
        }
        finally { ArchetypePreferences.Set("regent", previous); }
    }

    // 6.19.0 (M5): catalogue upgrade deltas are parsed; "cost" is absolute, deltas may be strings.
    private static void UpgradeDataIsParsed()
    {
        using var document = System.Text.Json.JsonDocument.Parse("{\"upgrade\":{\"damage\":\"+3\",\"cost\":0,\"cards\":1,\"strengthpower\":\"+1\",\"vulnerable\":\"+1\",\"remove_exhaust\":1}}");
        var upgrade = CardUpgrades.Parse(document.RootElement);
        if (upgrade is null || upgrade.Damage != 3 || upgrade.Cost != 0 || upgrade.Draw != 1 || upgrade.Scaling != 1 || upgrade.OtherEffects != 1 || !upgrade.RemovesExhaust)
            throw new InvalidOperationException("Card upgrade data was not parsed.");
        var card = Card("UP_CARD", "Attack", cost: 2, damage: 6) with { Upgrade = upgrade };
        var upgraded = CardUpgrades.Upgraded(card);
        if (upgraded.Cost != 0 || upgraded.Damage != 9 || upgraded.Draw != 1)
            throw new InvalidOperationException("Upgraded card numbers are wrong.");
        // 2 energy cut (14) + 1.8 damage + 5 draw + 5 exhaust + 3 other + 5 strength = 33.8 → capped at 15.
        if (CardUpgrades.Value(card) != 15m || CardUpgrades.Value(Card("NO_DATA", "Skill")) != 3m)
            throw new InvalidOperationException("Upgrade value is not bounded.");
    }

    // 6.19.0 (M5): an upgraded reward card scores above the base card and is shown as "Name+".
    private static void UpgradedOfferScoresHigher()
    {
        var card = Card("UP_OFFER", "Skill", cost: 1, block: 5) with { Upgrade = new CardUpgrade(null, 0, 3, 1, 0, false, false, false, 0) };
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["UP_OFFER"] = card };
        var context = new RunContext("ironclad", [], [], 0, 2, 15, 70, 80, 99, null, 1m, 0, 0, 0, []);
        var plain = DeckBuildScoring.Evaluate(context, ["UP_OFFER"], catalog, Metrics("UP_OFFER")).Offers[0];
        var upgraded = DeckBuildScoring.Evaluate(context, ["UP_OFFER"], catalog, Metrics("UP_OFFER"), null, new HashSet<string> { "UP_OFFER" }).Offers[0];
        if (upgraded.Final <= plain.Final || upgraded.Name != "UP_OFFER+" || !ScoreExplanation.Formula(upgraded).Contains("улучшенная версия", StringComparison.Ordinal))
            throw new InvalidOperationException($"Upgraded offer was not valued: base {plain.Final}, upgraded {upgraded.Final}.");
    }

    // 6.19.0 (M5): upgraded deck copies use their upgraded cost; the planner upgrades the card
    // whose upgrade is worth most (a cost cut beats +2 damage).
    private static void UpgradedDeckAndPlannerUseUpgradeValue()
    {
        var costCut = Card("COST_CUT", "Skill", cost: 2, block: 8) with { Upgrade = new CardUpgrade(1, 0, 0, 0, 0, false, false, false, 0) };
        var smallBump = Card("SMALL_BUMP", "Attack", cost: 1, damage: 7) with { Upgrade = new CardUpgrade(null, 2, 0, 0, 0, false, false, false, 0) };
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["COST_CUT"] = costCut, ["SMALL_BUMP"] = smallBump };
        // SMALL_BUMP comes first, so a tie would pick it: only the cost-cut value can win.
        var deck = new[] { "SMALL_BUMP", "COST_CUT" };
        var plain = new RunContext("ironclad", deck, [], 0, 2, 15, 70, 80, 99, null, 1.5m, 1, 1, 0, []) { CardStates = [new("SMALL_BUMP", 0, 1), new("COST_CUT", 0, 1)] };
        var upgraded = plain with { CardStates = [new("SMALL_BUMP", 0, 1), new("COST_CUT", 1, 1)] };
        if (CardUpgrades.Value(costCut) != 7m || CardUpgrades.Value(smallBump) != 2m)
            throw new InvalidOperationException("One energy of cost reduction must be worth 7 points.");
        if (DeckBuildScoring.Evaluate(upgraded, [], catalog, Metrics()).AverageCost >= DeckBuildScoring.Evaluate(plain, [], catalog, Metrics()).AverageCost)
            throw new InvalidOperationException("Upgraded deck copy kept its base cost.");
        var plan = DeckActionPlanner.Create(plain, new BuildAssessment("", [], [], 1m, 50, []), catalog);
        if (!plan.Contains("улучшить: COST_CUT", StringComparison.Ordinal))
            throw new InvalidOperationException("Planner did not pick the most valuable upgrade: " + plan);
    }

    // 6.19.0 (L5): personal corrections apply, character keys win, values are clamped to ±30.
    private static void TierOverridesApply()
    {
        var parsed = TierOverrides.Parse("// note\n{ \"cards\": { \"OVR_CARD\": 8, \"ironclad:OVR_CARD\": -12, \"big\": 99 }, \"relics\": { \"OVR_RELIC\": 6, } }");
        try
        {
            TierOverrides.TestOverrides = parsed;
            if (TierOverrides.ForCard("silent", "OVR_CARD") != 8m || TierOverrides.ForCard("ironclad", "ovr card") != -12m ||
                TierOverrides.ForCard("silent", "BIG") != 30m || TierOverrides.ForRelic("defect", "OVR_RELIC") != 6m || TierOverrides.ForCard("silent", "OTHER") != 0m)
                throw new InvalidOperationException("Tier override lookup is wrong.");
            var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase) { ["OVR_CARD"] = Card("OVR_CARD", "Skill") };
            var context = new RunContext("ironclad", [], [], 0, 2, 15, 80, 80, 99, null, 1m, 0, 0, 0, []);
            var score = DeckBuildScoring.Evaluate(context, ["OVR_CARD"], catalog, Metrics("OVR_CARD")).Offers[0];
            if (score.Adjustments?.Any(x => x.Label == "ваша поправка" && x.Value == -12m) != true || !ScoreExplanation.Formula(score).Contains("(ваша поправка)", StringComparison.Ordinal))
                throw new InvalidOperationException("Tier override is not visible in the formula: " + ScoreExplanation.Formula(score));
            var plan = ShopPlanBuilder.Create(context, [], [new ShopItem("OVR_RELIC", 150)], catalog, Metrics(), Metrics("OVR_RELIC"));
            if (!plan.Contains("ваша поправка +6", StringComparison.Ordinal))
                throw new InvalidOperationException("Relic override is not visible in the shop plan.");
            if (HasCyrillic(ModLocalization.Translate(ScoreExplanation.Formula(score) + "\n" + plan, AdvisorLanguage.English)))
                throw new InvalidOperationException("6.19 text is not fully translated.");
        }
        finally { TierOverrides.TestOverrides = null; }
    }

    // 6.20.0: Spire Codex rejects a0..a9 (400 "unknown bracket"), which hid all advice below A10.
    private static void BracketMapsToSupportedValues()
    {
        RunContext At(int ascension) => new("ironclad", [], [], ascension, 1, 2, 80, 80, 99, null, 1m, 0, 0, 0, []);
        if (At(0).Bracket != "all" || At(2).Bracket != "all" || At(9).Bracket != "all" || At(10).Bracket != "a10" || At(20).Bracket != "a10")
            throw new InvalidOperationException("Run brackets must map to all/a10.");
    }

    private static void EventKeysAndMetricsParse()
    {
        var (eventId, optionId) = EventKeys.Parse("SELF_HELP_BOOK.pages.INITIAL.options.READ_ENTIRE_BOOK");
        if (eventId != SpireCodexMetricsClient.NormalizeId("SELF_HELP_BOOK") || optionId != SpireCodexMetricsClient.NormalizeId("READ_ENTIRE_BOOK"))
            throw new InvalidOperationException("Event text key was not split: " + eventId + "/" + optionId);
        if (EventKeys.Parse("NO_OPTIONS_HERE").Option is not null || EventKeys.Parse(null).Event is not null)
            throw new InvalidOperationException("Keys without options must not produce an option id.");
        var parsed = EventMetricsClient.Parse("""{"rows":[{"event":"SELF_HELP_BOOK","option":"READ_ENTIRE_BOOK","share":40.5,"win_rate":12.3,"lift":2.4,"lift_n":900},{"event":"X","share":1}]}""");
        if (parsed.Count != 1 || !parsed.TryGetValue(EventMetricsClient.Key("SELF_HELP_BOOK", "READ_ENTIRE_BOOK"), out var row) || row.Lift != 2.4m || row.LiftSamples != 900 || row.Share != 40.5m)
            throw new InvalidOperationException("Event metrics were not parsed.");
    }

    // 7.6.1 (owner report): the card reward showed the Pick Coach bonus ("похожие победные колоды")
    // after Pick Coach answered, and "Обновить" re-scored without it, because the refresh used the
    // "pending" state captured before the answer. Every evaluation now takes a new snapshot.
    private static void RefreshUsesPickCoachAnswer()
    {
        var catalog = new[] { Card("COACH_PICK", "Skill", block: 6), Card("ATTACK", "Attack", damage: 6), Card("DEFEND", "Skill", block: 5) }
            .ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        var metrics = Metrics("COACH_PICK");
        var context = new RunContext("ironclad", ["ATTACK", "ATTACK", "DEFEND", "DEFEND"], [], 0, 2, 20, 70, 80, 99, null, 1m, 2, 2, 0, []);
        var answer = new TaskCompletionSource<CoachAdvice?>();
        var pending = CoachSnapshot.Of(answer.Task);
        answer.SetResult(new CoachAdvice("test build", .5m, [new CoachOffer("COACH_PICK", "Coach Pick", 9m, .6m)]));
        var answered = CoachSnapshot.Of(answer.Task);
        if (!pending.Pending || pending.Advice is not null || pending.Map is not null ||
            answered.Pending || answered.Advice is null || answered.Map?.ContainsKey("COACH_PICK") != true)
            throw new InvalidOperationException("A coach snapshot must follow the answer of Pick Coach.");
        var failed = CoachSnapshot.Of(Task.FromException<CoachAdvice?>(new HttpRequestException("offline")));
        if (failed.Pending || failed.Advice is not null)
            throw new InvalidOperationException("A failed Pick Coach request is finished and has no advice.");
        bool HasCoach(CoachSnapshot snapshot) => DeckBuildScoring.Evaluate(context, ["COACH_PICK", "ATTACK"], catalog, metrics, snapshot.Map).Offers
            .First(x => x.Id == "COACH_PICK").Adjustments?.Any(x => x.Label == "похожие победные колоды") == true;
        if (!HasCoach(answered) || HasCoach(pending))
            throw new InvalidOperationException("The Pick Coach adjustment must appear exactly when Pick Coach has answered.");
    }

    // 7.6.1: Pick Coach scores nearly every offered card positively; an absolute bonus lifted the
    // whole reward over the take threshold (fitted without Pick Coach). Only differences count now.
    private static void CoachBonusIsRelativeToTheOffer()
    {
        var catalog = new[] { Card("OFFER_A", "Skill", block: 7), Card("OFFER_B", "Attack", damage: 8), Card("OFFER_C", "Skill", draw: 1), Card("ATTACK", "Attack", damage: 6), Card("DEFEND", "Skill", block: 5) }
            .ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        var metrics = Metrics("OFFER_A", "OFFER_B", "OFFER_C");
        var context = new RunContext("ironclad", ["ATTACK", "ATTACK", "ATTACK", "DEFEND", "DEFEND", "DEFEND"], [], 0, 2, 22, 60, 80, 99, null, 1m, 3, 3, 0, []);
        string[] offer = ["OFFER_A", "OFFER_B", "OFFER_C"];
        Dictionary<string, CoachOffer> Coach(decimal a, decimal b, decimal c) => new(StringComparer.OrdinalIgnoreCase)
        { ["OFFER_A"] = new("OFFER_A", "A", a, 0m), ["OFFER_B"] = new("OFFER_B", "B", b, 0m), ["OFFER_C"] = new("OFFER_C", "C", c, 0m) };
        decimal CoachPart(OfferScore x) => x.RawAdjustments?.Where(a => a.Label == "похожие победные колоды").Sum(a => a.Value) ?? 0m;
        var plain = DeckBuildScoring.Evaluate(context, offer, catalog, metrics).Offers.ToDictionary(x => x.Id);
        var even = DeckBuildScoring.Evaluate(context, offer, catalog, metrics, Coach(10m, 10m, 10m)).Offers.ToDictionary(x => x.Id);
        if (offer.Any(id => even[id].Final != plain[id].Final || CoachPart(even[id]) != 0m))
            throw new InvalidOperationException("Equal coach scores must not move the take/skip verdict.");
        var uneven = DeckBuildScoring.Evaluate(context, offer, catalog, metrics, Coach(12m, 0m, 0m)).Offers.ToDictionary(x => x.Id);
        if (CoachPart(uneven["OFFER_A"]) != 8m || CoachPart(uneven["OFFER_B"]) != -4m || CoachPart(uneven["OFFER_C"]) != -4m)
            throw new InvalidOperationException("The coach bonus must be the difference from the offer's mean coach score: " +
                string.Join(", ", offer.Select(id => $"{id} {CoachPart(uneven[id])}")));
        if (DeckBuildScoring.CoachCentre(offer, null) != 0m || DeckBuildScoring.CoachCentre(["OFFER_A", "UNLISTED"], Coach(12m, 0m, 0m)) != 6m)
            throw new InvalidOperationException("A card Pick Coach does not list counts as score 0 in the centre.");
    }

    // 7.6 (Steam report): Slippery Bridge advised "Hold On" on every page until it became lethal,
    // because the survivor-biased lift of HOLD_ON_N grows with N. The verdict now follows the card
    // at stake, the next random card and the HP price.
    private static void SlipperyBridgeFollowsTheCardAtStake()
    {
        var catalog = new[]
        {
            Card("STRIKE_IRONCLAD", "Attack", damage: 6, rarity: "basic"), Card("DEFEND_IRONCLAD", "Skill", block: 5, rarity: "basic"),
            Card("INJURY", "Curse", rarity: "curse"), Card("KEY_POWER", "Power", rarity: "rare"), Card("KEY_POWER_TWO", "Power", rarity: "rare"),
            Card("WEAK_SKILL", "Skill", block: 3), Card("ORDINARY_ATTACK", "Attack", damage: 9)
        }.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        EntityMetric Metric(string id, decimal lift) => new(id, id, .3m, 40m, 5000, Lift: lift, LiftSamples: 5000);
        var metrics = new[] { Metric("KEY_POWER", 25m), Metric("KEY_POWER_TWO", 25m), Metric("WEAK_SKILL", -12m), Metric("ORDINARY_ATTACK", 9.5m) }
            .ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var deck = new[] { "STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "STRIKE_IRONCLAD", "DEFEND_IRONCLAD", "DEFEND_IRONCLAD",
            "DEFEND_IRONCLAD", "DEFEND_IRONCLAD", "KEY_POWER", "KEY_POWER_TWO", "WEAK_SKILL", "ORDINARY_ATTACK" };
        RunContext Run(int hp) => new("ironclad", deck, [], 0, 1, 8, hp, 80, 99, null, 1.1m, 6, 5, 2, []);
        BridgeCard C(string id) => new(id, false);
        var starters = new[] { C("STRIKE_IRONCLAD"), C("STRIKE_IRONCLAD"), C("DEFEND_IRONCLAD"), C("DEFEND_IRONCLAD"), C("WEAK_SKILL") };
        BridgeAdvice Advise(string shown, int hp, int cost, BridgeCard[] pool) =>
            SlipperyBridgeAdvisor.Advise(Run(hp), new BridgeState(C(shown), cost, pool), catalog, metrics);

        var ordinary = SlipperyBridgeAdvisor.Measure(Run(80), C("ORDINARY_ATTACK"), catalog, metrics).Delta;
        if (ordinary <= SlipperyBridgeAdvisor.MinimumSaving || ordinary >= SlipperyBridgeAdvisor.KeyCard)
            throw new InvalidOperationException("Fixture: ORDINARY_ATTACK must be an ordinary card, got " + ordinary);
        if (Advise("ORDINARY_ATTACK", 80, 3, starters).HoldOn != true || Advise("ORDINARY_ATTACK", 80, 7, starters).HoldOn != false ||
            Advise("KEY_POWER", 80, 7, starters).HoldOn != true)
            throw new InvalidOperationException("An ordinary card is worth up to 5 HP per roll, a key card up to 8.");
        if (!Advise("STRIKE_IRONCLAD", 80, 3, starters).OvercomeLine.Contains("бесплатное удаление", StringComparison.Ordinal))
            throw new InvalidOperationException("Losing a starter card must be named a free removal.");
        if (!Advise("WEAK_SKILL", 80, 3, starters).OvercomeLine.Contains("пропустили", StringComparison.Ordinal))
            throw new InvalidOperationException("A card below the take threshold must be named weak.");
        if (Advise("KEY_POWER", 80, 3, starters).HoldOn != true)
            throw new InvalidOperationException("A key card with a pool of starter cards and full HP must be held on to.");
        if (Advise("STRIKE_IRONCLAD", 80, 3, starters).HoldOn != false || Advise("INJURY", 80, 3, starters).HoldOn != false)
            throw new InvalidOperationException("Losing a starter card or a curse is a free removal: never pay HP to keep it.");
        if (Advise("WEAK_SKILL", 80, 3, starters).HoldOn != false)
            throw new InvalidOperationException("A card below the take threshold must not cost HP.");
        if (Advise("KEY_POWER", 42, 3, starters).HoldOn != false || Advise("KEY_POWER", 44, 3, starters).HoldOn != true)
            throw new InvalidOperationException("Holding on must stop below half of max HP.");
        if (Advise("KEY_POWER", 80, SlipperyBridgeAdvisor.KeyCostLimit + 1, starters).HoldOn != false)
            throw new InvalidOperationException("The rising HP price must end the holds.");
        if (Advise("KEY_POWER", 80, 3, [C("KEY_POWER_TWO")]).HoldOn != false)
            throw new InvalidOperationException("Holding on is pointless when the next card is as valuable.");

        // The panel: no lift for the bridge (HOLD_ON_0 has +15 pp here), the verdict decides the star.
        var events = new Dictionary<string, EventOptionMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [EventMetricsClient.Key("SLIPPERY_BRIDGE", "HOLD_ON_0")] = new("SLIPPERY_BRIDGE", "HOLD_ON_0", 30m, 50m, 15m, 9000),
            [EventMetricsClient.Key("SLIPPERY_BRIDGE", "OVERCOME")] = new("SLIPPERY_BRIDGE", "OVERCOME", 40m, 40m, 3m, 9000)
        };
        EventChoice[] choices = [new("Overcome", "SLIPPERY_BRIDGE", "OVERCOME", null, false), new("Hold On", "SLIPPERY_BRIDGE", "HOLD_ON_0", null, false)];
        var noRelics = new Dictionary<string, EntityMetric>();
        var overcome = EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: Advise("STRIKE_IRONCLAD", 80, 3, starters));
        var best = EventAdvisor.Best(overcome);
        if (overcome.Any(x => x.Lift is not null) || best is null || best.Choice.OptionId != "OVERCOME" ||
            EventAdvisor.Tag(overcome[0], best).Text != "★ лучше" || EventAdvisor.Tag(overcome[1], best).Text != "не стоит")
            throw new InvalidOperationException("Slippery Bridge must follow the verdict, not the survivor-biased lift.");
        var unknown = EventAdvisor.Rate(choices, events, noRelics, null, _ => "local");
        if (EventAdvisor.Best(unknown) is not null || unknown.Any(x => x.Lift is not null || x.Line != EventAdvisor.BridgeUnknown))
            throw new InvalidOperationException("Without the card at stake the bridge must show no star and no lift.");
        var loading = EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: BridgeAdvice.Loading);
        if (EventAdvisor.Best(loading) is not null)
            throw new InvalidOperationException("No star before the card is valued.");
        var text = string.Join("\n", EventAdvisor.Format(overcome),
            EventAdvisor.Format(EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: Advise("KEY_POWER", 80, 3, starters))),
            EventAdvisor.Format(EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: Advise("WEAK_SKILL", 80, 3, starters))),
            EventAdvisor.Format(EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: Advise("KEY_POWER", 42, 3, starters))),
            EventAdvisor.Format(EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: Advise("KEY_POWER", 80, 9, starters))),
            EventAdvisor.Format(EventAdvisor.Rate(choices, events, noRelics, null, _ => "local", bridge: Advise("KEY_POWER", 80, 3, [C("KEY_POWER_TWO")]))),
            EventAdvisor.Format(unknown), EventAdvisor.Format(loading), "★ лучше", "не стоит");
        var english = ModLocalization.Translate(text, AdvisorLanguage.English);
        if (System.Text.RegularExpressions.Regex.IsMatch(english, "[А-Яа-яЁё]"))
            throw new InvalidOperationException("Slippery Bridge text is not fully translated: " + english);
    }

    private static void EventAdviceUsesCommunityLift()
    {
        var events = new Dictionary<string, EventOptionMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [EventMetricsClient.Key("EV", "GOOD")] = new("EV", "GOOD", 30m, 15m, 3.5m, 4000),
            [EventMetricsClient.Key("EV", "DEADLY")] = new("EV", "DEADLY", 10m, 20m, 9m, 4000),
            [EventMetricsClient.Key("EV", "THIN")] = new("EV", "THIN", 5m, 10m, 6m, EventAdvisor.MinimumSamples - 1),
        };
        var relics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [SpireCodexMetricsClient.NormalizeId("ANCIENT_RELIC")] = new("ANCIENT_RELIC", "Ancient Relic", null, 40m, 2000, Lift: 1.2m, LiftSamples: 2000)
        };
        EventChoice Choice(string option, bool lethal = false, string? relic = null) => new(option, "EV", option, relic, lethal);
        var rated = EventAdvisor.Rate([Choice("GOOD"), Choice("DEADLY", lethal: true), Choice("THIN"), Choice("RELIC", relic: "ANCIENT_RELIC"), Choice("NONE")],
            events, relics, null, _ => "local");
        if (rated[0].Source != "event" || rated[0].Lift != 3.5m || rated[2].Source != "local" || rated[3].Source != "relic" || rated[3].Lift != 1.2m || rated[4].Line != "local")
            throw new InvalidOperationException("Event options must use event lift, relic lift, or the local hint.");
        var text = EventAdvisor.Format(rated);
        if (!text.Contains("★ GOOD") || text.Contains("★ DEADLY") || text.Contains("★ THIN"))
            throw new InvalidOperationException("The best mark must skip lethal and low-sample options: " + text);
        // 6.22.5: Ancient options that do not expose their relic are matched by option ID or name.
        var ancientRelics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [SpireCodexMetricsClient.NormalizeId("SEAL_OF_GOLD")] = new("SEAL_OF_GOLD", "Seal of Gold", null, 40m, 8000, Lift: 14.5m, LiftSamples: 8000),
            [SpireCodexMetricsClient.NormalizeId("STORYBOOK")] = new("STORYBOOK", "Storybook", null, 40m, 9000, Lift: 17.1m, LiftSamples: 9000),
        };
        var ancientNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["STORYBOOK"] = "Сказка", ["SEAL_OF_GOLD"] = "Золотая печать" };
        var byOption = new EventChoice("Золотая печать Даёт энергию", "TEZCATARA", "SEAL_OF_GOLD", null, false);
        var byName = new EventChoice("Сказка Получить 1 «Ярчайшее пламя».", "TEZCATARA", "OPTION_2", null, false);
        var unknown = new EventChoice("Сказочный суп", "TEZCATARA", "SOUP", null, false);
        if (EventAdvisor.RelicOf(byOption, ancientRelics, null) != "SEAL_OF_GOLD" || EventAdvisor.RelicOf(byName, ancientRelics, ancientNames) != "STORYBOOK" ||
            EventAdvisor.RelicOf(unknown, ancientRelics, ancientNames) is not null ||
            EventAdvisor.Rate([byOption, byName, unknown], new Dictionary<string, EventOptionMetric>(), ancientRelics, ancientNames, _ => "local").Select(x => x.Source).SequenceEqual(["relic", "relic", "local"]) != true)
            throw new InvalidOperationException("Ancient options must find their relic by option ID or name.");
        // 6.22.2: the same verdict on the option buttons.
        var best = EventAdvisor.Best(rated);
        var tags = rated.Select(x => EventAdvisor.Tag(x, best)).ToArray();
        if (tags[0] != ("+3.5 п.п.", "good", true) || tags[1] != ("⚠ смерть", "high", false) || tags[2].Best || tags[4].Text != "" ||
            EventAdvisor.Tag(rated[0] with { Lift = -1m }, best).Severity != "medium" ||
            HasCyrillic(ModLocalization.Translate(string.Join(" ", tags.Select(x => x.Text)), AdvisorLanguage.English)))
            throw new InvalidOperationException("Option tags are wrong: " + string.Join(" | ", tags));
        if (!EventAdvisor.Format(EventAdvisor.Rate([Choice("NONE")], events, relics, null, _ => "local")).Contains("Статистики по этому событию нет"))
            throw new InvalidOperationException("An event without data must say so.");
    }

    private static void PotionAdviceRespectsSlots()
    {
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [SpireCodexMetricsClient.NormalizeId("STRONG")] = new("STRONG", "Strong", null, 40m, 3000, Lift: 3m, LiftSamples: 3000, UseRate: .8m),
            [SpireCodexMetricsClient.NormalizeId("WEAK")] = new("WEAK", "Weak", null, 40m, 3000, Lift: -1m, LiftSamples: 3000),
            [SpireCodexMetricsClient.NormalizeId("HELD")] = new("HELD", "Held", null, 40m, 3000, Lift: .5m, LiftSamples: 3000),
        };
        RunContext Context(params string[] held) => new("ironclad", [], [], 0, 1, 5, 80, 80, 99, null, 1m, 0, 0, 0, []) { Potions = held, PotionSlots = 2 };
        string Verdict(RunContext context, string id, decimal? risk = null) => PotionAdvisor.Rate(context, [(id, 0)], metrics, null, risk)[0].Verdict;
        if (!Verdict(Context("HELD"), "STRONG").StartsWith("брать: есть свободный слот") ||
            !Verdict(Context("HELD"), "WEAK").StartsWith("можно пропустить") ||
            !Verdict(Context("HELD"), "WEAK", .5m).StartsWith("брать: впереди опасный участок") ||
            !Verdict(Context("HELD", "HELD"), "STRONG").StartsWith("заменить Held") ||
            !Verdict(Context("HELD", "HELD"), "WEAK").StartsWith("слоты заняты"))
            throw new InvalidOperationException("Potion verdicts do not follow slots, lift and risk.");
        if (!PotionAdvisor.Format(Context("HELD"), []).Contains("Слоты зелий: 1/2"))
            throw new InvalidOperationException("Potion slots must be shown.");
    }

    private static void ScoreBreakdownGroupsAdjustments()
    {
        var score = new OfferScore("X", "X", 71m, 50m, 0m, "", "", .9m,
            Adjustments: [new(15m, "нужна защита"), new(4m, "нужен добор"), new(-6m, "копия 3"), new(8m, "синергия архетипа"), new(.2m, "граница шкалы")],
            CommunityLift: 2m, LiftSamples: 800);
        var text = ScoreExplanation.Breakdown(score);
        if (!text.Contains("База (статистика сообщества): 50") || !text.Contains("Потребности колоды: +19 (нужна защита, нужен добор)") ||
            !text.Contains("Копии и размер колоды: -6") || !text.Contains("Архетип и синергия: +8") || !text.Contains("Итог: 71/100") ||
            text.Contains("Граница шкалы") || !text.Contains("Лифт сообщества: +2.0 п.п. по 800 выборам"))
            throw new InvalidOperationException("Score breakdown is wrong: " + text);
        if (text.IndexOf("Потребности колоды", StringComparison.Ordinal) > text.IndexOf("Копии и размер колоды", StringComparison.Ordinal))
            throw new InvalidOperationException("Breakdown groups must keep their order.");
        var clamped = ScoreExplanation.Breakdown(score with { Final = 65m });
        if (!clamped.Contains("Граница шкалы и округление: -6") || ScoreExplanation.GroupOf("что-то новое") != "Прочее")
            throw new InvalidOperationException("Breakdown must show the clamp remainder: " + clamped);
    }

    private static void Release620TextIsTranslated()
    {
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [SpireCodexMetricsClient.NormalizeId("HELD")] = new("HELD", "Held", null, 40m, 3000, Lift: .5m, LiftSamples: 3000, UseRate: .5m),
            [SpireCodexMetricsClient.NormalizeId("WEAK")] = new("WEAK", "Weak", null, 40m, 3000, Lift: -1m, LiftSamples: 3000),
        };
        var open = new RunContext("ironclad", [], [], 0, 1, 5, 80, 80, 99, null, 1m, 0, 0, 0, []) { Potions = ["HELD"], PotionSlots = 2 };
        var full = open with { Potions = ["WEAK", "WEAK"] };
        var unread = open with { PotionSlots = 0 };
        var events = new Dictionary<string, EventOptionMetric>(StringComparer.OrdinalIgnoreCase) { [EventMetricsClient.Key("EV", "A")] = new("EV", "A", 30m, 15m, 3.5m, 4000) };
        var relics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase) { ["R"] = new("R", "Relic", null, 40m, 900, Lift: 1m, LiftSamples: 900) };
        var score = new OfferScore("X", "X", 66m, 50m, 0m, "", "", .9m, Adjustments: [new(15m, "нужна защита"), new(-6m, "копия 2"), new(4m, "синергия архетипа"),
            new(2m, "ценность в акте 1"), new(3m, "улучшенная версия"), new(2m, "ваша история выборов"), new(1m, "X")], CommunityLift: 1m, LiftSamples: 400);
        var raw = string.Join("\n",
            "BUILD ADVISOR · награды",
            PotionAdvisor.Format(open, PotionAdvisor.Rate(open, [("HELD", 50), ("WEAK", 0), ("NEW", 500)], metrics, null)),
            PotionAdvisor.Format(open, PotionAdvisor.Rate(open, [("WEAK", 0)], metrics, null, .5m)),
            PotionAdvisor.Format(full, PotionAdvisor.Rate(full, [("HELD", 0), ("WEAK", 0)], metrics, null)),
            PotionAdvisor.Format(unread, []),
            EventAdvisor.Format(EventAdvisor.Rate([new("A", "EV", "A", null, false), new("B", "EV", "B", "R", false), new("C", "EV", "C", null, true)], events, relics, null, _ => "")),
            EventAdvisor.Format(EventAdvisor.Rate([new("C", "EV", "C", null, false)], events, relics, null, _ => "")),
            ScoreExplanation.Breakdown(score), ScoreExplanation.Breakdown(score with { Final = 100m }),
            "Статистика сообщества недоступна — оценка по каталогу карт и локальной модели.");
        var english = ModLocalization.Translate(raw, AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("6.20 text is not fully translated: " + english);
    }

    // 6.21.0 (M6): rest wins at low HP, before a boss and at high risk; a strong upgrade wins at
    // healthy HP; a full-HP rest is worth nothing; community lift is reference only.
    private static void CampfireAdviceWeighsHpRiskAndUpgrade()
    {
        RunContext At(int hp, string next = "monster") => new("ironclad", [], [], 0, 1, 10, hp, 80, 99, null, 1m, 0, 0, 0, [])
            { Route = new RouteSnapshot("rest_site", [new RouteOption([next])]) };
        (string, decimal)? upgrade = ("Bash", 8m);
        string[] both = ["HEAL", "SMITH"];
        string? Pick(RunContext context, decimal risk, (string, decimal)? up = null) => CampfireAdvisor.Advise(context, both, 24m, risk, up ?? upgrade).Recommended;
        if (Pick(At(70), .15m) != "SMITH" || Pick(At(80), .9m) != "SMITH")
            throw new InvalidOperationException("Healthy HP must upgrade.");
        if (Pick(At(25), .1m) != "HEAL" || Pick(At(45), .6m) != "HEAL" || Pick(At(55), .2m, ("Bash", 4m)) != "HEAL")
            throw new InvalidOperationException("Low HP or high risk must rest.");
        if (Pick(At(60, "boss"), .2m) != "HEAL" || Pick(At(60), .2m) != "SMITH")
            throw new InvalidOperationException("A boss next must tip a mid-HP campfire to rest.");
        if (CampfireAdvisor.RestValue(At(80), 24m, 1m) != 0m || CampfireAdvisor.Advise(At(70), ["HEAL"], 24m, .1m, upgrade).Recommended != "HEAL")
            throw new InvalidOperationException("Full HP rest has no value; a lone rest option is still the advice.");
        var metrics = CampfireAdvisor.Parse("""{"rows":[{"choice":"HEAL","name":"Rest","share":38.6,"win_rate":40.8,"lift":-2.0,"lift_n":8891209,"low_hp_share":65.5},{"choice":"SMITH","name":"Smith","share":54.6,"lift":14.7,"lift_n":100,"low_hp_share":14.9}]}""");
        if (metrics.Count != 2 || metrics["HEAL"].Lift != -2m || metrics["SMITH"].LowHpShare != 14.9m)
            throw new InvalidOperationException("Campfire metrics were not parsed.");
        var advice = CampfireAdvisor.Advise(At(25), both, 24m, .3m, upgrade, metrics);
        if (advice.Recommended != "HEAL" || !advice.Text.Contains("Лучшее улучшение, если HP хватает: Bash") || !advice.Text.Contains("справочно"))
            throw new InvalidOperationException("Campfire text is incomplete: " + advice.Text);
        var english = ModLocalization.Translate(string.Join("\n", advice.Text, CampfireAdvisor.Advise(At(70), both, 24m, .1m, upgrade).Text,
            CampfireAdvisor.Advise(At(70), ["SMITH"], null, null, null).Text, CampfireAdvisor.Advise(At(70), ["DIG"], null, null, null).Text,
            CampfireAdvisor.Advise(new RunContext("ironclad", [], [], 0, 1, 1, 0, 0, 0, null, 1m, 0, 0, 0, []), both, null, null, upgrade).Text, "BUILD ADVISOR · костёр"), AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Campfire text is not translated: " + english);
    }

    // 6.21.0 (M9): relic roles shift the community baseline by deck need; ranking is on the
    // win-rate scale; Ancient options use the same score when the run is known.
    private static void RelicAdviceFollowsDeckNeeds()
    {
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            [SpireCodexMetricsClient.NormalizeId("SOZU")] = new("SOZU", "Sozu", null, 40m, 3000, CodexScore: 50m, Lift: 4.4m, LiftSamples: 3000),
            [SpireCodexMetricsClient.NormalizeId("TUNGSTEN_ROD")] = new("TUNGSTEN_ROD", "Tungsten Rod", null, 40m, 3000, CodexScore: 55m, Lift: 5.3m, LiftSamples: 3000),
            [SpireCodexMetricsClient.NormalizeId("MEMBERSHIP_CARD")] = new("MEMBERSHIP_CARD", "Membership Card", null, 40m, 3000, Lift: 3.8m, LiftSamples: 3000),
        };
        RunContext Context(decimal cost = 1m, int hp = 70, int act = 1, int gold = 150) => new("ironclad", [], [], 0, act, 5, hp, 80, gold, null, cost, 0, 0, 0, []);
        decimal Final(RunContext c, string id, decimal? risk = null) => RelicAdvisor.Score(c, id, metrics, null, risk).Final;
        if (Final(Context(1.8m), "SOZU") != 74m || Final(Context(1m), "SOZU") != 50m)
            throw new InvalidOperationException("Energy relics must follow deck cost.");
        if (Final(Context(hp: 20), "TUNGSTEN_ROD") != 71m || Final(Context(), "TUNGSTEN_ROD", .5m) != 63m || Final(Context(), "TUNGSTEN_ROD", .1m) != 55m)
            throw new InvalidOperationException("Survival relics must follow HP and risk.");
        var economyBase = TakeSkipModel.ZeroLiftScore + 3.8m / TakeSkipModel.PointsPerScore;
        if (Final(Context(act: 3, gold: 50), "MEMBERSHIP_CARD") != decimal.Round(economyBase - 8m, 4) && Math.Abs(Final(Context(act: 3, gold: 50), "MEMBERSHIP_CARD") - (economyBase - 8m)) > .01m ||
            Math.Abs(Final(Context(gold: 50), "MEMBERSHIP_CARD") - (economyBase + 10m)) > .01m || Final(Context(), "UNKNOWN_RELIC") != 50m)
            throw new InvalidOperationException("Economy relics must lose value in Act 3; unknown relics stay at 50.");
        var ranked = RelicAdvisor.Rank(Context(1.8m), ["TUNGSTEN_ROD", "SOZU"], metrics);
        var text = RelicAdvisor.Format(Context(1.8m), ranked);
        if (ranked[0].Id != "SOZU" || !text.StartsWith("Act 1") || !text.Contains("★ Sozu") || !text.Contains("Совет: Sozu") || !text.Contains("Потребности колоды: +24"))
            throw new InvalidOperationException("Relic ranking must follow deck needs: " + text);
        if (RelicAdvisor.Rank(Context(1m), ["TUNGSTEN_ROD", "SOZU"], metrics)[0].Id != "TUNGSTEN_ROD")
            throw new InvalidOperationException("Without an energy need the higher community relic wins.");
        var choice = new EventChoice("Take", "ANCIENT", "TAKE", "SOZU", false);
        var withRun = EventAdvisor.Rate([choice], new Dictionary<string, EventOptionMetric>(), metrics, null, _ => "", Context(1.8m))[0];
        var without = EventAdvisor.Rate([choice], new Dictionary<string, EventOptionMetric>(), metrics, null, _ => "")[0];
        if (without.Lift != 4.4m || withRun.Lift <= without.Lift || !withRun.Line.Contains("решает дефицит энергии"))
            throw new InvalidOperationException("Ancient relic options must use the deck-aware relic score.");
        var raw = string.Join("\n", text, RelicAdvisor.Format(Context(), RelicAdvisor.Rank(Context(hp: 20, act: 3, gold: 50), ["TUNGSTEN_ROD", "MEMBERSHIP_CARD", "X"], metrics, null, .5m)),
            RelicAdvisor.Format(Context(), RelicAdvisor.Rank(Context(gold: 50), ["SOZU", "MEMBERSHIP_CARD"], metrics, null, .5m)),
            RelicAdvisor.Format(Context(), []), RelicAdvisor.Format(Context(), RelicAdvisor.Rank(Context(), ["X", "Y"], metrics)), withRun.Line,
            "Статистика сообщества недоступна — оценка по ролям реликвий и колоде.", "Sozu: у похожих победных билдов 40%", "BUILD ADVISOR · реликвии\n\nЗагрузка общей статистики…");
        var english = ModLocalization.Translate(raw, AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Relic text is not translated: " + english);
    }

    // 6.21.0 (M7): the review counts agreement, ranks divergences by the win-rate value given up,
    // treats a skip as 0 and compares agreement in wins and losses only with enough runs.
    private static void RunReviewComparesChoicesWithAdvice()
    {
        var skip = PersonalRunDiary.SkipMarker;
        PersonalDecision D(string seed, int floor, string chosen, string advised, params (string Id, decimal Delta)[] deltas) =>
            new(DateTimeOffset.UnixEpoch, "ironclad", 1, floor, deltas.Select(x => x.Id).ToArray(), chosen, null, seed, advised,
                deltas.ToDictionary(x => x.Id, x => x.Delta, StringComparer.OrdinalIgnoreCase));
        var diary = new List<PersonalDecision>
        {
            D("RUN", 3, "A", "A", ("A", 3m), ("B", 1m)),
            D("RUN", 6, "B", "A", ("A", 4m), ("B", 1.5m)),
            D("RUN", 9, "C", skip, ("C", -1.2m)),
            D("RUN", 12, skip, "D", ("D", 2m)),
            D("RUN", 14, "E", "F", ("E", 2m), ("F", 1m)),
            new(DateTimeOffset.UnixEpoch, "ironclad", 1, 2, ["OLD"], "OLD", null),
        };
        if (RunReview.Loss(diary[1]) != 2.5m || RunReview.Loss(diary[2]) != 1.2m || RunReview.Loss(diary[3]) != 2m || RunReview.Loss(diary[4]) != -1m || RunReview.Loss(diary[5]) is not null)
            throw new InvalidOperationException("Review losses must compare advice and choice on the win-rate scale.");
        var text = RunReview.Build("RUN", false, 15, diary, [], id => id == "B" ? "Bravo" : id);
        if (!text.Contains("поражение · этаж 15") || !text.Contains("совпало с советом: 1/5 (20%)") ||
            text.IndexOf("Bravo вместо A (−2.5", StringComparison.Ordinal) < 0 || text.IndexOf("этаж 6", StringComparison.Ordinal) > text.IndexOf("этаж 12", StringComparison.Ordinal) ||
            !text.Contains("пропуск вместо D (−2.0") || text.Contains("E вместо F") || !text.Contains("Всего по оценке мода: −5.7"))
            throw new InvalidOperationException("Run review is wrong: " + text);
        if (!RunReview.Build("OTHER", true, 50, diary, []).Contains("не записано"))
            throw new InvalidOperationException("A run without decisions must say so.");
        var many = new List<PersonalDecision>(diary);
        var outcomes = new List<RunOutcome>();
        for (var i = 0; i < 6; i++)
        {
            var seed = "S" + i; var win = i < 3;
            many.Add(D(seed, 5, win ? "A" : "B", "A", ("A", 2m), ("B", 1m)));
            outcomes.Add(new RunOutcome(DateTimeOffset.UnixEpoch, "ironclad", seed, win, win ? 50 : 20, 0));
        }
        var across = RunReview.Build("S0", true, 50, many, outcomes);
        if (!across.Contains("в победах 100% (3), в поражениях 0% (3)") || !across.Contains("Записано забегов: 6 · побед 3 (50%) · средний этаж 35") ||
            !RunReview.Build("S0", true, 50, many, outcomes.Take(4).ToArray()).Contains("сейчас побед 3, поражений 1"))
            throw new InvalidOperationException("Cross-run comparison is wrong: " + across);
        var english = ModLocalization.Translate(string.Join("\n", text, across, RunReview.Build("OTHER", true, 50, diary, []), RunReview.Build("S0", true, 50, many, outcomes.Take(4).ToArray()),
            RunReview.Build("S0", true, 50, [D("S0", 1, "A", "A", ("A", 1m))], []), "BUILD ADVISOR · итог"), AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Run review is not translated: " + english);
    }

    // 6.21.0: short dictionary keys used to replace fragments inside longer words
    // ("достаточно" → "toстаточно", "потребности" → "потребнThorns").
    private static void TranslationReplacesWholeWords()
    {
        if (ModLocalization.ReplaceWords("достаточно до 5", "до", "to") != "достаточно to 5" ||
            ModLocalization.ReplaceWords("Тип: Атака; архетип", "Тип", "Type") != "Type: Атака; архетип" ||
            ModLocalization.ReplaceWords("(до)", "до", "to") != "(to)" || ModLocalization.ReplaceWords("x · y", " · ", "/") != "x/y")
            throw new InvalidOperationException("Dictionary keys must match whole words.");
        var english = ModLocalization.Translate("Недостаточно похожих ранов · потребности колоды · Локальный совет по реликвиям:", AdvisorLanguage.English);
        if (english.Contains("to", StringComparison.Ordinal) && english.Contains("toстат", StringComparison.Ordinal) || english.Contains("Thorns") || english.Contains("relicм"))
            throw new InvalidOperationException("A short key corrupted a word: " + english);
        if (ModLocalization.Translate("Недостаточно похожих ранов", AdvisorLanguage.English) != "Not enough similar runs")
            throw new InvalidOperationException("Older texts must be translated.");
    }

    // 6.21.1: the deck grid hands holders to other cards while scrolling; a badge must follow the
    // card, new rows must get badges and holders that left the grid must lose them.
    private static void RecycledGridBadgesFollowCards()
    {
        var shown = new Dictionary<int, string> { [1] = "BASH", [2] = "STRIKE", [3] = "ANGER" };
        bool Scored(string id) => id != "CURSE";
        var (create, remove) = BuildAdvisor.UI.BadgeTracking.Changes(shown, [(1, "BASH"), (2, "INFLAME"), (4, "CLOTHESLINE"), (5, "CURSE"), (2, "INFLAME")], Scored);
        if (create.Count != 2 || !create.Contains((2, "INFLAME")) || !create.Contains((4, "CLOTHESLINE")) ||
            remove.Count != 2 || !remove.Contains(2) || !remove.Contains(3))
            throw new InvalidOperationException("Grid badges must follow the card each holder shows.");
        var (none, kept) = BuildAdvisor.UI.BadgeTracking.Changes(shown, [(1, "bash"), (2, "STRIKE"), (3, "ANGER")], Scored);
        if (none.Count != 0 || kept.Count != 0) throw new InvalidOperationException("Unchanged holders must keep their badges.");
    }

    // 6.22.0 (H1): an elite is worth it at healthy HP and avoided when the expected damage would
    // kill; a rest heals when HP is low; each node carries the forecast of its best path.
    private static void RoutePlannerWeighsRewardsAgainstHp()
    {
        RouteNode N(string id, string type, params string[] children) => new(id, type, children);
        var graph = new RouteGraph(["E", "M"], new Dictionary<string, RouteNode>
        {
            ["E"] = N("E", "elite", "R"), ["M"] = N("M", "monster", "R"),
            ["R"] = N("R", "rest_site", "B"), ["B"] = N("B", "boss"),
        });
        var damage = new RouteDamage(10m, 28m, 46m);
        RunContext At(int hp) => new("ironclad", [], [], 0, 1, 5, hp, 80, 100, null, 1m, 0, 0, 0, []);
        var healthy = RoutePlanner.Plan(At(80), graph, damage);
        if (healthy.PathCount != 2 || healthy.Best?.Nodes[0].Id != "E" || !healthy.ByNode["E"].OnBest || healthy.ByNode["M"].OnBest)
            throw new InvalidOperationException("At full HP the elite path must win.");
        var low = RoutePlanner.Plan(At(27), graph, damage with { Boss = 30m });
        if (low.Best?.Nodes[0].Id != "M" || !low.Top.Any(x => x.Lethal && x.Nodes[0].Id == "E"))
            throw new InvalidOperationException("An elite that kills on average damage must be avoided.");
        var rest = low.Best!.Nodes.First(x => x.Type == "rest_site");
        if (!rest.Rest || rest.Heal != 24m || rest.HpAfter != 41m || low.Best.HpAtBoss != 41m || low.Best.Lethal)
            throw new InvalidOperationException("Low HP must rest before the boss: " + rest);
        var nearFull = RoutePlanner.Plan(At(80), new RouteGraph(["M"], new Dictionary<string, RouteNode> { ["M"] = N("M", "monster", "R"), ["R"] = N("R", "rest_site", "B"), ["B"] = N("B", "boss") }), damage with { Monster = 4m });
        if (nearFull.ByNode["R"].Rest || !healthy.ByNode["R"].Rest)
            throw new InvalidOperationException("The campfire must upgrade near full HP and rest at 52/80 before the boss.");
        // Penalty 30 × (share − 0.15)², doubled for the boss: elite 28/80 → 1.2; boss 46/76 → 12.4.
        if (healthy.Best.Penalty != 13.6m || RoutePlanner.Severity(healthy.ByNode["B"]) != "high")
            throw new InvalidOperationException("Danger penalty or severity is wrong: " + healthy.Best.Penalty);
        var elite = healthy.ByNode["E"];
        if (RoutePlanner.Label(elite) != "−28 → 52" || RoutePlanner.Severity(elite) != "medium" || RoutePlanner.Severity(low.ByNode["E"]) != "high" ||
            RoutePlanner.Label(rest) != "+24 HP" || RoutePlanner.Label(nearFull.ByNode["R"]) != "улучш.")
            throw new InvalidOperationException("Map labels are wrong.");
        // Cycles and missing children must not hang or crash the walk.
        var odd = new RouteGraph(["A"], new Dictionary<string, RouteNode> { ["A"] = N("A", "monster", "C", "X"), ["C"] = N("C", "unknown", "A") });
        if (RoutePlanner.Plan(At(80), odd, damage).PathCount != 1)
            throw new InvalidOperationException("Route walk must stop at cycles.");
        var json = """{"encounters":[{"room_type":"monster","total":1000,"fatal":10,"avg_damage":10,"characters":[{"character":"IRONCLAD","total":600,"fatal":3,"avg_damage":12}]},{"room_type":"monster","total":1000,"fatal":10,"avg_damage":8,"characters":[{"character":"IRONCLAD","total":100,"avg_damage":50}]},{"room_type":"elite","total":500,"fatal":40,"avg_damage":30}]}""";
        var parsed = RoutePlanner.ParseDamage(json, "CHARACTER.IRONCLAD");
        if (parsed.Monster != decimal.Round((12m * 600 + 8m * 1000) / 1600m, 1) || parsed.Elite != 30m || parsed.Boss != 0m)
            throw new InvalidOperationException("Encounter damage must weight fights and use large character rows only: " + parsed);
        var english = ModLocalization.Translate(string.Join("\n", RoutePlanner.Format(At(80), healthy), RoutePlanner.Format(At(27), low),
            RoutePlanner.Format(At(26), RoutePlanner.Plan(At(26), new RouteGraph([], new Dictionary<string, RouteNode>()), damage)),
            RoutePlanner.Label(nearFull.ByNode["R"]), "BUILD ADVISOR · маршрут", "★ путь",
            "Костёр: отдых +24 HP (HP 26 → 50).", "Костёр: HP 70 хватает — улучшение карты.",
            "Ожидаемый урон 28 (среднее Spire Codex для этого акта) · HP 80 → 52 · 35% текущего HP.", "Без боя."), AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Route text is not translated: " + english);
    }

    // 6.22.0 (H2): the target is the closest developed community cluster, two close developed
    // clusters form a hybrid, readiness is the similarity, missing defining cards get a bonus.
    private static void ArchetypeDirectionUsesCommunityClusters()
    {
        ArchetypeEntity E(string id) => new(id, id.ToLowerInvariant());
        ArchetypeCluster C(string key, decimal similarity, decimal winRate, params string[] cards) =>
            new(key, key, similarity, 10m, winRate, cards.Select(E).ToArray(), [E("RELIC_" + key)]);
        var context = new RunContext("ironclad", ["STRIKE_IRONCLAD", "SHRUG_IT_OFF", "BODY_SLAM"], ["RELIC_BLOCK"], 0, 1, 6, 70, 80, 99, null, 1m, 0, 0, 0, []);
        var raw = C("RAW", 85m, .4m, "SHRUG_IT_OFF", "BODY_SLAM", "IRON_WAVE");
        var block = C("BLOCK", 78m, 46m, "BODY_SLAM", "BARRICADE", "ENTRENCH");
        var strength = C("STRENGTH", 74m, 50m, "INFLAME", "HEAVY_BLADE", "SPOT_WEAKNESS");
        var far = C("FAR", 60m, 70m, "DEMON_FORM", "LIMIT_BREAK", "REAPER");
        var direction = ArchetypeAdvisor.Choose(context, [raw, block, strength, far], true)!;
        if (direction.Primary.Key != "BLOCK" || direction.Secondary?.Key != "STRENGTH" || !direction.Name.Contains("×"))
            throw new InvalidOperationException("The closest developed cluster must win and a close developed one must form a hybrid.");
        if (direction.Missing.Any(x => x.Id == "BODY_SLAM") || !direction.Missing.Any(x => x.Id == "BARRICADE") || !direction.KeyCards.Contains("INFLAME"))
            throw new InvalidOperationException("Missing defining cards are wrong.");
        if (ArchetypeAdvisor.Choose(context, [raw, block, strength with { Similarity = 70m }], true)!.Secondary is not null ||
            ArchetypeAdvisor.Choose(context, [raw, far], true)!.Primary.Key != "RAW" || ArchetypeAdvisor.Choose(context, [raw, far], true)!.Target?.Key != "FAR" ||
            ArchetypeAdvisor.Choose(context, [raw, far with { Similarity = 45m }], true)!.Target is not null || ArchetypeAdvisor.Choose(context, [], true) is not null)
            throw new InvalidOperationException("Hybrids need a close partner; a far developed cluster must not replace the closest one.");
        var aimed = ArchetypeAdvisor.Choose(context, [raw, far], true)!;
        if (ArchetypeAdvisor.Bonus(aimed, "DEMON_FORM", context.Cards) != ArchetypeAdvisor.KeyCardBonus || aimed.KeyCards.Contains("IRON_WAVE") ||
            !ArchetypeAdvisor.Format(aimed, [raw, far]).Contains("Цель — ближайшее развитое направление: FAR"))
            throw new InvalidOperationException("An undeveloped closest cluster must aim at the closest developed one.");
        if (ArchetypeAdvisor.Bonus(ArchetypeAdvisor.Choose(context, [far with { Similarity = 40m }], true), "DEMON_FORM", context.Cards) != 0m)
            throw new InvalidOperationException("A distant target must not push its key cards.");
        if (ArchetypeAdvisor.Choose(context, [block with { Similarity = 57m }, strength with { Similarity = 55m }], true)!.Secondary is not null)
            throw new InvalidOperationException("A hybrid needs both clusters above the readiness minimum.");
        if (ArchetypeAdvisor.Bonus(direction, "BARRICADE", context.Cards) != ArchetypeAdvisor.KeyCardBonus || ArchetypeAdvisor.Bonus(direction, "BODY_SLAM", context.Cards) != 0m ||
            ArchetypeAdvisor.Bonus(direction, "ANGER", context.Cards) != 0m || ArchetypeAdvisor.Bonus(ArchetypeAdvisor.Choose(context, [raw], true), "IRON_WAVE", context.Cards) != 0m)
            throw new InvalidOperationException("Key card bonus must go only to missing defining cards of a developed target.");
        var local = ArchetypeAdvisor.LocalCandidates(context, [block, strength, C("BLOCK2", 0m, 30m, "SHRUG_IT_OFF", "BODY_SLAM", "X") with { Relics = [E("RELIC_BLOCK")] }]);
        if (local.Count != 2 || local[0].Key != "BLOCK2" || local[0].Similarity != 73.3m || local[1].Similarity != 46.7m)
            throw new InvalidOperationException("Local readiness must weigh defining cards 80% and relics 20%: " + string.Join(", ", local.Select(x => x.Key + " " + x.Similarity)));
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["BARRICADE"] = Card("BARRICADE", "Power", cost: 3, block: 0, rarity: "rare"),
            ["ANGER"] = Card("ANGER", "Attack", cost: 0, damage: 6, rarity: "common"),
        };
        var scored = DeckBuildScoring.Evaluate(context, ["BARRICADE", "ANGER"], catalog, new Dictionary<string, EntityMetric>(), null, null, direction).Offers;
        if (scored.First(x => x.Id == "BARRICADE").Adjustments?.Any(x => x.Label == "ключевая карта архетипа") != true ||
            scored.First(x => x.Id == "ANGER").Adjustments?.Any(x => x.Label == "ключевая карта архетипа") == true)
            throw new InvalidOperationException("Scoring must apply the key card bonus.");
        using (var doc = System.Text.Json.JsonDocument.Parse("""[{"key":"A+B","name":"A + B","similarity":83.0,"share":11.8,"win_rate":0.4,"defining_cards":[{"id":"A","name":"a"},{"id":"B","name":"b"}],"defining_relics":[{"id":"R","name":"r"}]},{"name":"empty","defining_cards":[]}]"""))
        {
            var parsed = ArchetypeAdvisor.ParseClusters(doc.RootElement);
            if (parsed.Count != 1 || parsed[0].Similarity != 83m || parsed[0].WinRate != .4m || parsed[0].Cards.Count != 2 || parsed[0].Relics[0].Id != "R")
                throw new InvalidOperationException("Cluster JSON was not parsed.");
        }
        if (ArchetypeAdvisor.ParseCatalog("""{"characters":{"IRONCLAD":[{"name":"X","defining_cards":[{"id":"A"}]}]}}""", "CHARACTER.IRONCLAD").Count != 1)
            throw new InvalidOperationException("Archetype catalogue was not parsed.");
        var english = ModLocalization.Translate(string.Join("\n", ArchetypeAdvisor.Format(direction, [raw, block, strength, far]),
            ArchetypeAdvisor.Format(ArchetypeAdvisor.Choose(context, [raw], false), [raw]), ArchetypeAdvisor.Format(aimed, [raw, far]), ArchetypeAdvisor.Format(null, [])), AdvisorLanguage.English);
        if (HasCyrillic(english.Replace("shrug_it_off", "").Replace("body_slam", ""))) throw new InvalidOperationException("Archetype text is not translated: " + english);
    }

    // 7.4: an Ancient relic is valued against the other Ancient picks of the same act (corpus),
    // per character when it has enough runs, otherwise over every character.
    private static void AncientRelicsAreValuedAtTheirAct()
    {
        var shears = AncientRelicValues.Value("ironclad", 1, "PRECARIOUS_SHEARS");
        var tablet = AncientRelicValues.Value("ironclad", 1, "HEFTY_TABLET");
        if (shears is not { ForCharacter: true } || tablet is null || shears.Value.Pp <= tablet.Value.Pp)
            throw new InvalidOperationException("Act 1 Ancient values must rank Precarious Shears above Hefty Tablet.");
        var snecko = AncientRelicValues.Value("ironclad", 2, "SNECKO_EYE");
        if (snecko is not { ForCharacter: false } || snecko.Value.Runs < AncientRelicValues.MinimumCharacterRuns)
            throw new InvalidOperationException("A thin character cell must fall back to every character.");
        if (AncientRelicValues.Value("ironclad", 1, "SOZU") is not null || AncientRelicValues.Value("ironclad", 1, "NO_SUCH_RELIC") is not null)
            throw new InvalidOperationException("Only Ancient relics seen at that act have a value.");
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            ["PRECARIOUS_SHEARS"] = new("PRECARIOUS_SHEARS", "Precarious Shears", .5m, .5m, 5000, Lift: -9m, LiftSamples: 5000),
            ["SOZU"] = new("SOZU", "Sozu", .5m, .5m, 5000, Lift: 4.4m, LiftSamples: 5000),
        };
        var context = new RunContext("ironclad", [], [], 0, 1, 1, 80, 80, 99, null, 1m, 0, 0, 0, []);
        var rated = EventAdvisor.Rate([new EventChoice("Take", "NEOW", "PRECARIOUS_SHEARS", "PRECARIOUS_SHEARS", false), new EventChoice("Sozu", "NEOW", "SOZU", "SOZU", false)],
            new Dictionary<string, EventOptionMetric>(), metrics, null, _ => "", context);
        if (rated[0].Source != "ancient" || rated[0].Lift is not { } value || Math.Abs(value - shears.Value.Pp) > 1m || rated[1].Source != "relic")
            throw new InvalidOperationException("Ancient options must use the act value, other relics the run-long score: " + rated[0].Line);
        var text = EventAdvisor.Format(rated);
        if (!text.Contains("против среднего выбора у Древнего в акте 1") || !text.Contains(EventAdvisor.AncientNote))
            throw new InvalidOperationException("Ancient lines must say what they compare with: " + text);
        var english = ModLocalization.Translate(text, AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Ancient text is not translated: " + english);
    }

    // 7.5: community statistics of the played game version (Spire Codex version brackets).
    private static void StatisticsFollowTheGameVersion()
    {
        string[] stats = ["v0.113.1", "v0.113.0", "v0.111.2", "v0.111.0", "v0.110.1", "v0.109.0", "v0.111.0-rc.1", "NON-RELEASE-VERSION"];
        if (!StatsVersion.Candidates("v0.111.1", stats).SequenceEqual(["v0.111.0", "v0.110.1"]) ||
            !StatsVersion.Candidates("v0.113.1", stats).SequenceEqual(["v0.113.1", "v0.113.0", "v0.111.2"]) ||
            StatsVersion.Candidates(null, stats).Count != 0 || StatsVersion.Candidates("v0.111.1", []).Count != 0)
            throw new InvalidOperationException("Version slices must be the played major.minor (never newer), then the newest older one.");
        if (StatsVersion.Apply("a10", "v0.111.0") != "a10:v0.111.0" || StatsVersion.Apply("all", "v0.111.0") != "v0.111.0" ||
            StatsVersion.Apply("wr50", "v0.111.0") != "wr50" || StatsVersion.Apply("a10", null) != "a10")
            throw new InvalidOperationException("Version brackets are composed wrongly.");
        static bool Usable(string json) { using var document = System.Text.Json.JsonDocument.Parse(json); return StatsVersion.IsUsable(document.RootElement); }
        const string Row = "\"rows\":[{\"id\":\"X\",\"lift\":1.0,\"lift_n\":500}]";
        if (!Usable("{\"data_through\":\"2026-11-17\",\"total_runs\":194211," + Row + "}") ||
            Usable("{\"data_through\":null,\"total_runs\":2574872," + Row + "}") ||
            Usable("{\"data_through\":\"2026-11-17\",\"total_runs\":5000," + Row + "}") ||
            Usable("{\"data_through\":\"2026-11-17\",\"total_runs\":194211,\"rows\":[{\"id\":\"X\",\"lift\":null,\"lift_n\":0}]}"))
            throw new InvalidOperationException("A version slice is used only with a data date, enough runs and measured lifts.");
        if (CardRewardPatch.StatsVersionNote(null) != "" || !CardRewardPatch.StatsVersionNote("v0.111.0").Contains("0.111.0"))
            throw new InvalidOperationException("The statistics note must name the slice in use, and only then.");
        var english = ModLocalization.Translate(CardRewardPatch.StatsVersionNote("v0.111.0"), AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Statistics version note is not translated: " + english);
        // The Ancient table is refitted on v0.111.x: changed and new Ancient relics have values again.
        if (AncientRelicValues.ChangedSinceTable.Count != 0 || AncientRelicValues.Value("ironclad", 2, "TOASTY_MITTENS") is not { ForCharacter: true } ||
            AncientRelicValues.Value("ironclad", 1, "NEOWS_SACRIFICE") is null)
            throw new InvalidOperationException("The v0.111.x Ancient table must value the relics the patch changed or added.");
    }

    // 7.4 (H7): only corpus-verified relic × card synergies change the score.
    private static void RelicSynergiesAreCorpusVerified()
    {
        var catalog = new[] { Card("STRIKE", "Attack", damage: 6, rarity: "basic"), Card("INFLAME", "Power", rarity: "uncommon"), Card("POMMEL", "Attack", damage: 9),
                Card("CLOTHESLINE", "Attack", damage: 12) with { Signals = "DAMAGE WEAKPOWER WEAK" } }
            .ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), StringComparer.OrdinalIgnoreCase);
        OfferScore Score(string relic, string card) => DeckBuildScoring.Evaluate(
            new RunContext("ironclad", ["STRIKE"], [relic], 0, 2, 20, 80, 80, 99, null, 1m, 1, 0, 0, []), [card], catalog, Metrics(card)).Offers[0];
        bool Has(OfferScore s) => (s.Adjustments ?? []).Any(x => x.Label == "синергия с реликвией");
        // 7.5 (v0.111.x refit): Mummified Hand × Power up, Red Mask × Weak down; Game Piece dropped.
        var power = Score("MUMMIFIED_HAND", "INFLAME");
        var weak = Score("RED_MASK", "CLOTHESLINE");
        if (!Has(power) || power.Adjustments!.First(x => x.Label == "синергия с реликвией").Value <= 0 ||
            !Has(weak) || weak.Adjustments!.First(x => x.Label == "синергия с реликвией").Value >= 0 ||
            Has(Score("MUMMIFIED_HAND", "POMMEL")) || Has(Score("RED_MASK", "POMMEL")) || Has(Score("GAME_PIECE", "INFLAME")) ||
            Has(Score("SHURIKEN", "POMMEL")) || Has(Score("BURNING_BLOOD", "INFLAME")))
            throw new InvalidOperationException("Only corpus-verified synergies may change the score (Mummified Hand × Power, Red Mask × Weak).");
        var english = ModLocalization.Translate(ScoreExplanation.Breakdown(power) + "\n" + power.Reason, AdvisorLanguage.English);
        if (HasCyrillic(english)) throw new InvalidOperationException("Relic synergy text is not translated: " + english);
    }

    private static void LanguageSelectionAndTrilingualFallbacks()
    {
        // Positive: game language takes precedence over UI culture; unsupported/missing game language falls back to UI culture, then English.
        if (ModLocalization.DetectLanguage("zhs", "en-US") != AdvisorLanguage.Chinese ||
            ModLocalization.DetectLanguage("zht", "ru-RU") != AdvisorLanguage.Chinese ||
            ModLocalization.DetectLanguage("zh", "en-US") != AdvisorLanguage.Chinese ||
            ModLocalization.DetectLanguage("rus", "zh-CN") != AdvisorLanguage.Russian ||
            ModLocalization.DetectLanguage("ru", "zh-CN") != AdvisorLanguage.Russian ||
            ModLocalization.DetectLanguage("eng", "zh-CN") != AdvisorLanguage.English ||
            ModLocalization.DetectLanguage("en", "zh-CN") != AdvisorLanguage.English ||
            ModLocalization.DetectLanguage("fra", "zh-CN") != AdvisorLanguage.Chinese ||
            ModLocalization.DetectLanguage(null, "zh-Hans") != AdvisorLanguage.Chinese ||
            ModLocalization.DetectLanguage("", "ru-RU") != AdvisorLanguage.Russian ||
            ModLocalization.DetectLanguage("jpn", "ja-JP") != AdvisorLanguage.English ||
            ModLocalization.DetectLanguage(null, null) != AdvisorLanguage.English)
            throw new InvalidOperationException("Auto language detection priority or fallback is wrong.");

        // Positive: valid settings.json values override auto-detection, "auto" delegates to DetectLanguage, and SettingsCode matches expected values.
        if (ModLocalization.ResolveLanguage("{\"Language\":\"auto\"}", "zhs", "en-US") != AdvisorLanguage.Chinese ||
            ModLocalization.ResolveLanguage("{\"Language\":\"auto\"}", "rus", "zh-CN") != AdvisorLanguage.Russian ||
            ModLocalization.ResolveLanguage("{\"Language\":\"auto\"}", null, "en-US") != AdvisorLanguage.English ||
            ModLocalization.ResolveLanguageSetting("{\"Language\":\"auto\"}") != AdvisorLanguageSetting.Auto ||
            ModLocalization.ResolveLanguage("{\"Language\":\"zh\"}", "eng", "en-US") != AdvisorLanguage.Chinese ||
            ModLocalization.ResolveLanguage("{\"Language\":\"zh-cn\"}", "rus", "ru-RU") != AdvisorLanguage.Chinese ||
            ModLocalization.ResolveLanguage("{\"Language\":\"en\"}", "rus", "ru-RU") != AdvisorLanguage.English ||
            ModLocalization.ResolveLanguage("{\"Language\":\"ru\"}", "zhs", "zh-CN") != AdvisorLanguage.Russian ||
            ModLocalization.SettingsCode(AdvisorLanguageSetting.Auto) != "auto" ||
            ModLocalization.SettingsCode(AdvisorLanguageSetting.Russian) != "ru" ||
            ModLocalization.SettingsCode(AdvisorLanguageSetting.English) != "en" ||
            ModLocalization.SettingsCode(AdvisorLanguageSetting.Chinese) != "zh" ||
            ModLocalization.SettingsCode(AdvisorLanguage.Russian) != "ru" ||
            ModLocalization.SettingsCode(AdvisorLanguage.English) != "en" ||
            ModLocalization.SettingsCode(AdvisorLanguage.Chinese) != "zh")
            throw new InvalidOperationException("Language settings JSON resolution or serialization code is wrong.");

        // Negative: invalid, empty, or malformed settings.json falls back cleanly to Auto + DetectLanguage.
        foreach (var badJson in new string?[] { null, "", "   ", "{}", "{\"Language\":\"\"}", "{\"Language\":\"fr\"}", "{invalid" })
        {
            if (ModLocalization.TryParseSettingsJson(badJson, out _))
                throw new InvalidOperationException("Invalid settings JSON must not parse as a valid language: " + badJson);
            if (ModLocalization.ResolveLanguageSetting(badJson) != AdvisorLanguageSetting.Auto ||
                ModLocalization.ResolveLanguage(badJson, null, "zh-CN") != AdvisorLanguage.Chinese ||
                ModLocalization.ResolveLanguage(badJson, null, "fr-FR") != AdvisorLanguage.English)
                throw new InvalidOperationException("Invalid settings JSON fallback failed for: " + badJson);
        }

        // Positive + negative: UI chooser index round-trips Auto + all three languages and defaults unknown indices to Auto.
        if (BuildAdvisor.UI.AdviceOverlay.LanguageChooserIndex(AdvisorLanguageSetting.Auto) != 0 ||
            BuildAdvisor.UI.AdviceOverlay.LanguageChooserIndex(AdvisorLanguageSetting.Russian) != 1 ||
            BuildAdvisor.UI.AdviceOverlay.LanguageChooserIndex(AdvisorLanguageSetting.English) != 2 ||
            BuildAdvisor.UI.AdviceOverlay.LanguageChooserIndex(AdvisorLanguageSetting.Chinese) != 3 ||
            BuildAdvisor.UI.AdviceOverlay.LanguageFromChooserIndex(0) != AdvisorLanguageSetting.Auto ||
            BuildAdvisor.UI.AdviceOverlay.LanguageFromChooserIndex(1) != AdvisorLanguageSetting.Russian ||
            BuildAdvisor.UI.AdviceOverlay.LanguageFromChooserIndex(2) != AdvisorLanguageSetting.English ||
            BuildAdvisor.UI.AdviceOverlay.LanguageFromChooserIndex(3) != AdvisorLanguageSetting.Chinese ||
            BuildAdvisor.UI.AdviceOverlay.LanguageFromChooserIndex(-1) != AdvisorLanguageSetting.Auto ||
            BuildAdvisor.UI.AdviceOverlay.LanguageFromChooserIndex(99) != AdvisorLanguageSetting.Auto ||
            BuildAdvisor.UI.AdviceOverlay.AutoLanguageItemText(AdvisorLanguage.Russian) != "Авто (Русский)" ||
            BuildAdvisor.UI.AdviceOverlay.AutoLanguageItemText(AdvisorLanguage.English) != "Auto (English)" ||
            BuildAdvisor.UI.AdviceOverlay.AutoLanguageItemText(AdvisorLanguage.Chinese) != "自动 (简体中文)")
            throw new InvalidOperationException("Language chooser index mapping or Auto label is wrong.");

        // Positive: Chinese mode uses ApiLanguage="zhs" and translates mapped entries without leaving Cyrillic.
        var chineseSample = ModLocalization.Translate("Оценка вариантов · Архетип: Мороз · смешанный билд", AdvisorLanguage.Chinese);
        if (HasAnyCyrillic(chineseSample) || !chineseSample.Contains("选项评分", StringComparison.Ordinal) ||
            !chineseSample.Contains("冰霜", StringComparison.Ordinal) || !chineseSample.Contains("混合构筑", StringComparison.Ordinal))
            throw new InvalidOperationException("Chinese sample translation failed: " + chineseSample);

        // Positive: initial setting in regression starts at Auto, and switching modes updates Setting, Current, ApiLanguage, ActionLabel, and PickCoach fallback.
        var previousSetting = ModLocalization.Setting;
        try
        {
            if (previousSetting != AdvisorLanguageSetting.Auto)
                throw new InvalidOperationException("Initial regression language setting should be Auto.");

            ModLocalization.Set(AdvisorLanguage.Russian);
            if (ModLocalization.Setting != AdvisorLanguageSetting.Russian ||
                ModLocalization.ApiLanguage != "rus" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Remove) != "УДАЛ." ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Upgrade) != "УЛУЧШ." ||
                PickCoachClient.FallbackArchetypeName() != "смешанный билд")
                throw new InvalidOperationException("Russian trilingual dispatch failed.");

            ModLocalization.Set(AdvisorLanguage.English);
            if (ModLocalization.Setting != AdvisorLanguageSetting.English ||
                ModLocalization.ApiLanguage != "eng" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Remove) != "REMOVE" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Transform) != "CHANGE" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Upgrade) != "UPGRADE" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Enchant) != "ENCHANT" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Generic) != "SELECT" ||
                PickCoachClient.FallbackArchetypeName() != "mixed build")
                throw new InvalidOperationException("English trilingual dispatch failed.");

            ModLocalization.Set(AdvisorLanguage.Chinese);
            if (ModLocalization.Setting != AdvisorLanguageSetting.Chinese ||
                ModLocalization.ApiLanguage != "zhs" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Remove) != "移除" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Transform) != "变化" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Upgrade) != "升级" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Enchant) != "附魔" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Generic) != "选择" ||
                EventCardAdvisor.ActionLabel(EventCardPurpose.Gain) != "" ||
                PickCoachClient.FallbackArchetypeName() != "混合构筑")
                throw new InvalidOperationException("Chinese trilingual dispatch failed.");

            ModLocalization.Set(AdvisorLanguageSetting.Auto);
            if (ModLocalization.Setting != AdvisorLanguageSetting.Auto ||
                ModLocalization.Current != AdvisorLanguage.Russian ||
                ModLocalization.ApiLanguage != "rus")
                throw new InvalidOperationException("Switching back to Auto setting failed.");
        }
        finally { ModLocalization.Set(previousSetting); }
    }

    private static void ChineseDictionaryAndWordBoundariesAreValid()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (ru, en, zh) in ModLocalization.Translations)
        {
            if (string.IsNullOrWhiteSpace(ru) || string.IsNullOrWhiteSpace(en) || string.IsNullOrWhiteSpace(zh))
                throw new InvalidOperationException("Localization entry has empty text: " + ru);
            if (!seen.Add(ru))
                throw new InvalidOperationException("Duplicate localization key: " + ru);
            if (HasAnyCyrillic(en) || HasAnyCyrillic(zh))
                throw new InvalidOperationException($"Translated entry contains Cyrillic: {ru} -> {en} / {zh}");
        }

        // Whole-word boundaries must hold for Chinese too ("до" must not touch "достаточно", "Ости" must not touch "потребности").
        var boundary = ModLocalization.Translate("Недостаточно похожих ранов · потребности колоды · Локальный совет по реликвиям:", AdvisorLanguage.Chinese);
        if (HasAnyCyrillic(boundary) || boundary.Contains("荆棘", StringComparison.Ordinal) || !HasCjk(boundary))
            throw new InvalidOperationException("Chinese whole-word replacement failed: " + boundary);
        if (ModLocalization.ReplaceWords("достаточно до 5", "до", "至") != "достаточно 至 5" ||
            ModLocalization.ReplaceWords("Тип: Атака; архетип", "Тип", "类型") != "类型: Атака; архетип")
            throw new InvalidOperationException("Chinese word boundary helper regressed.");

        // Official Slay the Spire 2 Simplified Chinese terminology checks.
        var terms = ModLocalization.Translate(
            "Латоносец · Безмолвная · Дефект · Наследник · Призывающая · Талант · Заточки · Истощение · Хитрость · Гибель · Кузня · Клинок лорда · Звёзды · Игровая фигура: каждая сила тянет карту · " +
            EventAdvisor.BridgeNote,
            AdvisorLanguage.Chinese);
        foreach (var expected in new[] { "铁甲战士", "静默猎手", "故障机器人", "储君", "亡灵契约师", "能力", "小刀", "消耗", "奇巧", "灾厄", "铸造", "君王之剑", "辉星", "滑脚木桥", "再撑一会", "棋子" })
            if (!terms.Contains(expected, StringComparison.Ordinal))
                throw new InvalidOperationException($"Chinese terminology mismatch ({expected}): {terms}");
        if (HasAnyCyrillic(terms))
            throw new InvalidOperationException("Chinese terminology check left Cyrillic: " + terms);
    }

    private static void ChineseAdviceHasNoRussianFragments()
    {
        // 1. Card scoring, formula, breakdown, take/skip, action planner, shop plan.
        var card = new CardDefinition("CH_CARD", "Frost Card", "defect", "Skill", 1, 0, 8, 1, 0, "uncommon", "Gain Block. Draw 1.", new HashSet<string>(), null);
        var power = new CardDefinition("INFLAME", "Inflame", "ironclad", "Power", 1, 0, 0, 0, 0, "uncommon", "Gain 2 Strength.", new HashSet<string>(), null);
        var starter = new CardDefinition("STRIKE_DEFECT", "Strike", "defect", "Attack", 1, 6, 0, 0, 0, "basic", "Deal 6 damage.", new HashSet<string>(), null);
        var catalog = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase)
            { ["CH_CARD"] = card, ["INFLAME"] = power, ["STRIKE_DEFECT"] = starter };
        var context = new RunContext("defect", Enumerable.Repeat("CH_CARD", 16).Concat(["STRIKE_DEFECT", "STRIKE_DEFECT"]).ToArray(),
            ["MUMMIFIED_HAND", "RED_MASK"], 0, 3, 38, 30, 70, 150, null, 1.2m, 3, 15, 0, [])
        {
            Route = new RouteSnapshot("monster", [new RouteOption(["elite", "rest_site", "boss"])]),
            Potions = ["HELD"],
            PotionSlots = 2,
            History = ["Added Frost Card"]
        };
        var metrics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
        {
            ["CH_CARD"] = new("CH_CARD", "Frost Card", .5m, .55m, 1200, 62m, "B", 1.5m, 1200, 200),
            ["INFLAME"] = new("INFLAME", "Inflame", .5m, .60m, 1500, 75m, "A", 4.2m, 1500, 300),
            ["HELD"] = new("HELD", "Held Potion", null, 40m, 3000, Lift: .5m, LiftSamples: 3000, UseRate: .5m),
        };
        var assessment = DeckBuildScoring.Evaluate(context, ["CH_CARD", "INFLAME"], catalog, metrics);
        var score = assessment.Offers[0];
        var summary = AdviceSummaries.ForCards(assessment)!;
        var cardRaw = string.Join("\n",
            "BUILD ADVISOR · карты",
            assessment.Summary,
            ScoreExplanation.Formula(score),
            ScoreExplanation.Breakdown(score),
            score.TagText,
            score.Impact,
            summary.Verdict,
            summary.Detail,
            string.Join(" | ", summary.Chips),
            AdviceSummaries.SkipExplanation(TakeSkipModel.Evaluate(assessment)),
            DeckActionPlanner.Create(context, assessment, catalog),
            LocalDeckAdvisor.Snapshot(context),
            LocalDeckAdvisor.ForCards(context, ["CH_CARD"]),
            ShopPlanBuilder.Create(context, [new ShopItem("CH_CARD", 50)], [new ShopItem("SOZU", 150)], catalog, metrics, metrics),
            PotionAdvisor.Format(context, PotionAdvisor.Rate(context, [("HELD", 50)], metrics, null)),
            CardRewardPatch.StatsVersionNote("v0.111.0"));
        var cardZh = ModLocalization.Translate(cardRaw, AdvisorLanguage.Chinese);
        if (HasAnyCyrillic(cardZh) || !HasCjk(cardZh) || !cardZh.Contains("基准分", StringComparison.Ordinal) ||
            !cardZh.Contains("商店规划", StringComparison.Ordinal) || !cardZh.Contains("药水", StringComparison.Ordinal))
            throw new InvalidOperationException("Chinese card/shop advice invalid: " + cardZh);

        // 2. Events, Ancient relics, Slippery Bridge, Event card selection.
        var events = new Dictionary<string, EventOptionMetric>(StringComparer.OrdinalIgnoreCase)
            { [EventMetricsClient.Key("EV", "A")] = new("EV", "A", 30m, 15m, 3.5m, 4000) };
        var relics = new Dictionary<string, EntityMetric>(StringComparer.OrdinalIgnoreCase)
            { ["SOZU"] = new("SOZU", "Sozu", null, 40m, 3000, CodexScore: 50m, Lift: 4.4m, LiftSamples: 3000) };
        var bridgeState = new BridgeState(new BridgeCard("CH_CARD", false), 5, [new BridgeCard("STRIKE_DEFECT", false)]);
        var bridgeAdvice = SlipperyBridgeAdvisor.Advise(context, bridgeState, catalog, metrics);
        var eventRaw = string.Join("\n",
            "BUILD ADVISOR · событие",
            EventAdvisor.Format(EventAdvisor.Rate([
                new("Option A", "EV", "A", null, false),
                new("Take Sozu", "NEOW", "SOZU", "SOZU", false),
                new("Die", "EV", "C", null, true)
            ], events, relics, null, x => LocalDeckAdvisor.ForEvent(context, [x]).Split('\n').Last(), context)),
            EventAdvisor.BridgeNote,
            EventAdvisor.BridgeUnknown,
            bridgeAdvice.OvercomeLine,
            bridgeAdvice.HoldLine,
            "BUILD ADVISOR · выбор в событии\nЦель: удаление. Выберите от 1 до 2 карт.\nВысокая оценка означает лучший выбор именно для этой цели.\nчем выше оценка, тем выгоднее удалить карту\nАвтовыбор на экранах событий отключён: мод не подтверждает выбор и не мешает выбрать несколько карт.");
        var eventZh = ModLocalization.Translate(eventRaw, AdvisorLanguage.Chinese);
        if (HasAnyCyrillic(eventZh) || !HasCjk(eventZh) || !eventZh.Contains("滑脚木桥", StringComparison.Ordinal) ||
            !eventZh.Contains("事件分支", StringComparison.Ordinal))
            throw new InvalidOperationException("Chinese event advice invalid: " + eventZh);

        // 3. Campfire & Route & Relics & RunReview & Archetype & Team & UI labels.
        var campfireMetrics = new Dictionary<string, CampfireMetric>(StringComparer.OrdinalIgnoreCase)
            { ["HEAL"] = new("HEAL", "Rest", 35m, 45m, -2.1m, 500, 70m) };
        var campfireContext = context with { Relics = ["DREAM_CATCHER", "TINY_MAILBOX", "STONE_HUMIDIFIER", "MINIATURE_TENT"] };
        var campfireText = CampfireAdvisor.Advise(campfireContext, ["HEAL", "SMITH", "DIG", "LIFT", "COOK", "CLONE", "HATCH", "KINDLE", "MEND"],
            24m, .2m, ("Bash", 8m), campfireMetrics, new(1, 2, 2, 1, .4m)).Text;
        var graph = new RouteGraph(["A"], new Dictionary<string, RouteNode>
        {
            ["A"] = new("A", "monster", ["E", "R"]),
            ["E"] = new("E", "elite", ["B"]),
            ["R"] = new("R", "rest_site", ["B"]),
            ["B"] = new("B", "boss", [])
        });
        var routePlan = RoutePlanner.Plan(context, graph, new RouteDamage(8m, 22m, 30m));
        var relicRanked = RelicAdvisor.Rank(context with { AverageCost = 2.0m }, ["SOZU"], relics);
        var diary = new List<PersonalDecision>
        {
            new(DateTimeOffset.UnixEpoch, "ironclad", 1, 6, ["A", "B"], "B", null, "S1", "A",
                new Dictionary<string, decimal> { ["A"] = 4m, ["B"] = 1.5m })
        };
        var reviewText = RunReview.Build("S1", false, 15, diary, [new(DateTimeOffset.UnixEpoch, "ironclad", "S1", false, 15, 0)]);
        var teamSummary = TeamAdvisor.Summary([TeamAdvisor.Profile(new TeammateDeck("ironclad", ["INFLAME"], 40, 80), catalog, 3, 40)]);
        var archDirection = ArchetypeAdvisor.Choose(context, [
            new ArchetypeCluster("FROST", "Frost", 78m, 10m, 52m, [new("CH_CARD", "Frost Card")], [new("SOZU", "Sozu")])
        ], true);
        var miscRaw = string.Join("\n",
            "BUILD ADVISOR · костёр",
            campfireText,
            "BUILD ADVISOR · маршрут",
            RoutePlanner.Format(context, routePlan),
            "Костёр: отдых +24 HP (HP 26 → 50).",
            "Костёр: HP 70 хватает — улучшение карты.",
            "Ожидаемый урон 28 (среднее Spire Codex для этого акта) · HP 80 → 52 · 35% текущего HP.",
            "Без боя.",
            "BUILD ADVISOR · реликвии",
            RelicAdvisor.Format(context, relicRanked),
            "BUILD ADVISOR · итог",
            reviewText,
            teamSummary,
            ArchetypeAdvisor.Format(archDirection, []),
            "Совет · Искать карты · Анализ забега · Метки · Обновить · Автовыбор · Офлайн · Закрыть",
            "Все типы · Атака · Навык · Талант · Любая редкость · Обычная · Необычная · Редкая · Любая метка",
            "Сортировка: приоритет · Сортировка: польза колоде · Сортировка: надёжность · Сортировка: редкость",
            "Выживаемость · Темп · Масштабирование · Стабильность · Экономика · Последние изменения · История изменений пока пуста.",
            string.Join(" · ", BuildAdvisor.UI.UiStyles.All.Select(x => x.Name)));
        var miscZh = ModLocalization.Translate(miscRaw, AdvisorLanguage.Chinese);
        if (HasAnyCyrillic(miscZh) || !HasCjk(miscZh) || !miscZh.Contains("休息处", StringComparison.Ordinal) ||
            !miscZh.Contains("微型帐篷", StringComparison.Ordinal) || !miscZh.Contains("通往 Boss 路线", StringComparison.Ordinal) ||
            !miscZh.Contains("风格: 羊皮纸", StringComparison.Ordinal))
            throw new InvalidOperationException("Chinese campfire/route/relic/ui advice invalid: " + miscZh);
    }

    private static void ChineseTagReferenceIsComplete()
    {
        foreach (var tag in CardSemanticTags.Reference)
        {
            var chinese = ModLocalization.Translate(tag.Category + " " + tag.Label + " " + tag.Description, AdvisorLanguage.Chinese);
            if (HasAnyCyrillic(chinese) || !HasCjk(chinese))
                throw new InvalidOperationException($"Chinese tag reference is incomplete ({tag.Key}): {chinese}");
        }
    }

    private static void ChineseThemeAndHeightEstimation()
    {
        // Positive: CJK font fallback chain covers Windows/macOS/Linux without touching Godot runtime at static init.
        var fallbacks = BuildAdvisor.UI.AdvisorTheme.CjkFallbackFontNames;
        if (fallbacks.Length < 4 || fallbacks.Any(string.IsNullOrWhiteSpace) ||
            !fallbacks.Contains("Microsoft YaHei", StringComparer.Ordinal) ||
            !fallbacks.Contains("PingFang SC", StringComparer.Ordinal) ||
            !fallbacks.Contains("Noto Sans CJK SC", StringComparer.Ordinal) ||
            BuildAdvisor.UI.AdvisorTheme.FallbackWeightFor("PTSerif-Bold.ttf") != 700 ||
            BuildAdvisor.UI.AdvisorTheme.FallbackWeightFor("PTSerif-Regular.ttf") != 400 ||
            BuildAdvisor.UI.AdvisorTheme.FallbackWeightFor("Forum-Regular.ttf") != 400)
            throw new InvalidOperationException("CJK font fallback metadata is incomplete.");

        // Positive: long CJK paragraphs estimate significantly taller height than equal-length ASCII/Cyrillic.
        var zh600 = new string('牌', 600);
        var en600 = new string('A', 600);
        var ru600 = new string('Я', 600);
        var zhHeight = BuildAdvisor.UI.AdviceOverlay.HeightFor(zh600);
        var enHeight = BuildAdvisor.UI.AdviceOverlay.HeightFor(en600);
        var ruHeight = BuildAdvisor.UI.AdviceOverlay.HeightFor(ru600);
        if (enHeight != 290f || ruHeight != 290f || zhHeight != 540f || zhHeight <= enHeight)
            throw new InvalidOperationException($"HeightFor mismatch: zh={zhHeight}, en={enHeight}, ru={ruHeight}");

        // Positive: multi-line CJK text with punctuation and full-width chars wraps cleanly.
        var multiLineZh = string.Join('\n', Enumerable.Repeat(new string('牌', 40) + "，", 5));
        if (BuildAdvisor.UI.AdviceOverlay.HeightFor(multiLineZh) != 40 + 10 * 25)
            throw new InvalidOperationException("Multi-line CJK HeightFor did not wrap 40-char lines.");

        // Negative: short strings and empty/null keep minimum height, and ASCII width stays 1:1.
        if (BuildAdvisor.UI.AdviceOverlay.HeightFor(null) != 200f ||
            BuildAdvisor.UI.AdviceOverlay.HeightFor("") != 200f ||
            BuildAdvisor.UI.AdviceOverlay.HeightFor("Short English line") != 200f ||
            BuildAdvisor.UI.AdviceOverlay.DisplayWidth("abc") != 3d ||
            BuildAdvisor.UI.AdviceOverlay.DisplayWidth("中文。") != 6d)
            throw new InvalidOperationException("HeightFor baseline or width accounting regressed.");
    }

    private static void ChineseCatalogMatchesArchetypes()
    {
        // Real rows from Spire Codex /api/cards?lang=zhs.
        const string json = """
[
  {"id": "INFLAME", "name": "燃烧", "description": "获得2点[gold]力量[/gold]。", "type_key": "Power", "cost": 1, "color": "ironclad", "rarity_key": "Uncommon", "rarity": "罕见", "vars": {"StrengthPower": 2, "Strength": 2}, "powers_applied": [{"power": "力量", "power_key": "Strength", "amount": 2}]},
  {"id": "FEEL_NO_PAIN", "name": "无惧疼痛", "description": "每当有一张牌被[gold]消耗[/gold]时，获得3点[gold]格挡[/gold]。", "type_key": "Power", "cost": 1, "color": "ironclad", "rarity_key": "Uncommon", "rarity": "罕见", "vars": {"Power": 3}},
  {"id": "GLACIER", "name": "冰川", "description": "获得6点[gold]格挡[/gold]。\n[gold]生成[/gold]2个[gold]冰霜[/gold]充能球。", "type_key": "Skill", "cost": 2, "color": "defect", "rarity_key": "Uncommon", "rarity": "罕见", "vars": {"Block": 6}},
  {"id": "BIG_BANG", "name": "大爆炸", "description": "抽1张牌。 获得[energy:1]。 获得[star:1]。 [gold]铸造[/gold]5。", "type_key": "Skill", "cost": 0, "color": "regent", "rarity_key": "Rare", "rarity": "稀有", "vars": {"Cards": 1, "Energy": 1, "Forge": 5, "Stars": 1}, "keywords_key": ["Exhaust"]},
  {"id": "COUNTDOWN", "name": "倒数计时", "description": "在你的回合开始时，给予随机敌人6层[gold]灾厄[/gold]。", "type_key": "Power", "cost": 1, "color": "necrobinder", "rarity_key": "Uncommon", "rarity": "罕见", "vars": {"Countdown": 6, "CountdownPower": 6}, "powers_applied": [{"power_key": "Countdown"}]},
  {"id": "OFFERING", "name": "献祭", "description": "失去6点生命。 获得[energy:2]。 抽3张牌。", "type_key": "Skill", "cost": 0, "color": "ironclad", "rarity_key": "Rare", "rarity": "稀有", "vars": {"Cards": 3, "Energy": 2, "HpLoss": 6}},
  {"id": "BLADE_DANCE", "name": "刀刃之舞", "description": "添加3张[gold]小刀[/gold]到你的[gold]手牌[/gold]。", "type_key": "Skill", "cost": 1, "color": "silent", "rarity_key": "Common", "rarity": "普通", "vars": {"Cards": 3}, "keywords_key": ["Exhaust"]},
  {"id": "ACROBATICS", "name": "杂技", "description": "抽3张牌。 丢弃1张牌。", "type_key": "Skill", "cost": 1, "color": "silent", "rarity_key": "Uncommon", "rarity": "罕见", "vars": {"Cards": 3}},
  {"id": "NOXIOUS_FUMES", "name": "毒雾", "description": "在你的回合开始时，给予所有敌人2层[gold]中毒[/gold]。", "type_key": "Power", "cost": 1, "color": "silent", "rarity_key": "Uncommon", "rarity": "罕见", "vars": {"PoisonPerTurn": 2}},
  {"id": "DEFRAGMENT", "name": "碎片整理", "description": "获得1点[gold]集中[/gold]。", "type_key": "Power", "cost": 1, "color": "defect", "rarity_key": "Rare", "rarity": "稀有", "vars": {"Focus": 1, "FocusPower": 1}},
  {"id": "DEVOUR_LIFE", "name": "吞噬生命", "description": "每当你打出一张[gold]灵魂[/gold]时，[gold]召唤[/gold]1。", "type_key": "Power", "cost": 1, "color": "necrobinder", "rarity_key": "Rare", "rarity": "稀有"},
  {"id": "BASH", "name": "痛击", "description": "造成8点伤害。 给予2层[gold]易伤[/gold]。", "type_key": "Attack", "cost": 2, "color": "ironclad", "rarity_key": "Basic", "rarity": "基础", "vars": {"Damage": 8, "Vulnerable": 2}},
  {"id": "CAPTURE_SPIRIT", "name": "捕捉灵魂", "description": "敌人失去3点生命。 将3张[gold]灵魂[/gold]加入你的[gold]抽牌堆[/gold]。", "type_key": "Skill", "cost": 1, "color": "necrobinder", "rarity_key": "Uncommon", "rarity": "罕见"},
  {"id": "SCRAPE", "name": "刮削", "description": "造成7点伤害。 抽4张牌。 丢弃抽到的牌中耗能不为0[energy:1]的牌。", "type_key": "Attack", "cost": 1, "color": "defect", "rarity_key": "Uncommon", "rarity": "罕见"},
  {"id": "ARMAMENTS", "name": "武装", "description": "获得5点[gold]格挡[/gold]。 [gold]升级[/gold]你的[gold]手牌[/gold]中的1张牌。", "type_key": "Skill", "cost": 1, "color": "ironclad", "rarity_key": "Common", "rarity": "普通", "vars": {"Block": 5}}
]
""";
        var catalog = CardCatalogClient.Parse(json);
        CardDefinition Get(string id) => catalog[id];

        // Positive: Chinese cards match their archetypes both with Signals and by Chinese description alone (Signals="").
        var expected = new (string Id, string Archetype)[]
        {
            ("INFLAME", "Сила"), ("FEEL_NO_PAIN", "Истощение"), ("GLACIER", "Мороз"),
            ("BIG_BANG", "Кузня"), ("BIG_BANG", "Звёзды"), ("COUNTDOWN", "Гибель"),
            ("OFFERING", "Саморанение"), ("BLADE_DANCE", "Заточки"), ("ACROBATICS", "Сброс"),
            ("NOXIOUS_FUMES", "Яд"), ("DEFRAGMENT", "Фокус"), ("DEVOUR_LIFE", "Души"),
            ("DEVOUR_LIFE", "Призыв"), ("BASH", "Уязвимость")
        };
        foreach (var (id, archetype) in expected)
        {
            if (!DeckBuildScoring.CardMatchesArchetype(Get(id), archetype) ||
                !DeckBuildScoring.CardMatchesArchetype(Get(id) with { Signals = "" }, archetype))
                throw new InvalidOperationException($"{id} failed Chinese archetype match for {archetype}: {Get(id).Description}");
        }

        // Negative: unrelated Chinese descriptions and enemy HP loss / energy cost wording must not false-match.
        if (DeckBuildScoring.CardMatchesArchetype(Get("ARMAMENTS") with { Signals = "" }, "Сила") ||
            DeckBuildScoring.CardMatchesArchetype(Get("ARMAMENTS") with { Signals = "" }, "Истощение") ||
            DeckBuildScoring.CardMatchesArchetype(Get("ARMAMENTS") with { Signals = "" }, "Саморанение") ||
            DeckBuildScoring.CardMatchesArchetype(Get("CAPTURE_SPIRIT") with { Signals = "" }, "Саморанение") ||
            DeckBuildScoring.CardMatchesArchetype(Get("SCRAPE") with { Signals = "" }, "Истощение"))
            throw new InvalidOperationException("Chinese archetype matcher produced a false positive.");

        // Positive + negative: Chinese rarity and curse taxonomy.
        foreach (var (raw, expectedRarity) in new[] { ("普通", "Обычная"), ("罕见", "Необычная"), ("稀有", "Редкая"), ("基础", "Базовая"), ("特殊", "Особая") })
        {
            var card = Card("ZH_RARITY", "攻击", rarity: raw);
            if (CardTaxonomy.RarityName(raw) != expectedRarity || !CardTaxonomy.MatchesRarity(card, raw) || !CardTaxonomy.MatchesRarity(card, expectedRarity))
                throw new InvalidOperationException($"Chinese rarity mapping failed: {raw} -> {expectedRarity}");
        }
        if (CardTaxonomy.MatchesRarity(Card("ZH_RARITY", "攻击", rarity: "稀有"), "普通") ||
            !CardTaxonomy.IsRemovableCurse(Card("ZH_CURSE", "诅咒")))
            throw new InvalidOperationException("Chinese rarity negative check or curse classification failed.");

        // Positive + negative: Chinese semantic tag detection without Signals.
        var poisonCard = new CardDefinition("ZH_POISON", "带毒刺击", "silent", "攻击", 1, 6, 0, 0, 0, "普通", "造成6点伤害。 给予3层[gold]中毒[/gold]。", new HashSet<string>(), null);
        var gritCard = new CardDefinition("ZH_GRIT", "坚毅", "ironclad", "技能", 1, 0, 7, 0, 0, "普通", "获得7点[gold]格挡[/gold]。 随机[gold]消耗[/gold]1张牌。", new HashSet<string>(), null);
        var dummyCtx = new RunContext("silent", ["ZH_POISON"], [], 0, 1, 3, 60, 70, 99, null, 1m, 1, 0, 0, []);
        var poisonTags = CardSemanticTags.Detect(poisonCard, dummyCtx, 80m, 5m, [], []);
        var gritTags = CardSemanticTags.Detect(gritCard, dummyCtx, 75m, 5m, [], []);
        if (!poisonTags.Contains("ATTACK") || !poisonTags.Contains("POISON") || !poisonTags.Contains("POISON_PRODUCER") ||
            !gritTags.Contains("EXHAUST") || gritTags.Contains("EXHAUST_CONSUMER"))
            throw new InvalidOperationException("Chinese semantic tags mismatch.");

        // Positive + negative: Chinese LocalDeckAdvisor.EventHint matches official terms and ignores unrelated text.
        var lowHpContext = new RunContext("ironclad", [], [], 0, 1, 5, 20, 80, 50, null, 1.8m, 0, 0, 0, []);
        if (!LocalDeckAdvisor.EventHint("棱彩宝石：在每个回合开始时获得1点能量", lowHpContext).Contains("ВЫСОКИЙ ПРИОРИТЕТ", StringComparison.Ordinal) ||
            !LocalDeckAdvisor.EventHint("获得100金币", lowHpContext).Contains("золото", StringComparison.OrdinalIgnoreCase) ||
            !LocalDeckAdvisor.EventHint("获得1件随机遗物", lowHpContext).Contains("синергии", StringComparison.OrdinalIgnoreCase) ||
            !LocalDeckAdvisor.EventHint("获得1张诅咒牌", lowHpContext).Contains("проклятие", StringComparison.OrdinalIgnoreCase) ||
            !LocalDeckAdvisor.EventHint("回复20点生命", lowHpContext).Contains("HP", StringComparison.Ordinal) ||
            !LocalDeckAdvisor.EventHint("浮木：重掷奖励", lowHpContext).Contains("повторный выбор награды", StringComparison.Ordinal) ||
            !LocalDeckAdvisor.EventHint("古老牙齿：痛击变为破击", lowHpContext).Contains("Вмятина → Пролом", StringComparison.Ordinal) ||
            !LocalDeckAdvisor.EventHint("造成10点伤害", lowHpContext).Contains("оцените немедленную цену", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Chinese EventHint check failed.");
    }

    private static bool HasCyrillic(string text) => System.Text.RegularExpressions.Regex.IsMatch(text, "[А-Яа-яЁё]");
    private static bool HasAnyCyrillic(string text) => text.Any(ch => ch is >= '\u0400' and <= '\u04FF');
    private static bool HasCjk(string text) => text.Any(ch => ch is >= '\u4E00' and <= '\u9FFF');

    private static CardDefinition Card(string id, string type, int cost = 1, int damage = 0, int block = 0, int draw = 0, int energy = 0, string rarity = "common") =>
        new(id, id, "test", type, cost, damage, block, draw, energy, rarity, "", new HashSet<string>(), null);
    private static IReadOnlyDictionary<string, CardDefinition> Cards(params (string Id, string Name, string Type, int Cost, int Damage, int Block, int Draw, int Energy)[] values) =>
        values.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x.Id), x => new CardDefinition(x.Id, x.Name, "ironclad", x.Type, x.Cost, x.Damage, x.Block, x.Draw, x.Energy, "common", "", new HashSet<string>(), null), StringComparer.OrdinalIgnoreCase);
    private static IReadOnlyDictionary<string, EntityMetric> Metrics(params string[] ids) => ids.ToDictionary(x => SpireCodexMetricsClient.NormalizeId(x), x => new EntityMetric(x, x, .5m, .55m, 100), StringComparer.OrdinalIgnoreCase);
}
