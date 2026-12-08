using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;

namespace BuildAdvisor;

internal enum AdvisorLanguage { Russian, English, Chinese }
internal enum AdvisorLanguageSetting { Auto, Russian, English, Chinese }

internal static class ModPaths
{
    public static string UserData(params string[] parts)
    {
        // SpecialFolder is resolved by .NET on every supported OS and also keeps the
        // scoring model testable outside a running Godot process.
        var root = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(root)) root = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".local", "share");
        var path = Path.Combine(root, "BuildAdvisor");
        foreach (var part in parts) path = Path.Combine(path, part);
        return path;
    }
}

internal static class ModLocalization
{
    private sealed record Settings(string Language);
    private static readonly string SettingsPath = ModPaths.UserData("settings.json");
    private static AdvisorLanguageSetting? selectedSetting;
    private static bool settingsChecked;
    private static AdvisorLanguageSetting regressionSetting = AdvisorLanguageSetting.Auto;
    private static string? lastAutoGameLang;
    private static string? lastAutoUiCulture;
    private static AdvisorLanguage? lastAutoResolved;

    public static AdvisorLanguageSetting Setting
    {
        get
        {
            if (BuildAdvisor.Integration.BuildAdvisorRegression.IsRunning)
                return regressionSetting;
            if (selectedSetting is { } cached) return cached;
            if (!settingsChecked)
            {
                settingsChecked = true;
                if (TryLoadPersisted(out var persisted))
                {
                    selectedSetting = persisted;
                    return persisted;
                }
            }
            selectedSetting = AdvisorLanguageSetting.Auto;
            return AdvisorLanguageSetting.Auto;
        }
    }

    public static AdvisorLanguage Current
    {
        get
        {
            if (BuildAdvisor.Integration.BuildAdvisorRegression.IsRunning)
            {
                return regressionSetting switch
                {
                    AdvisorLanguageSetting.Russian => AdvisorLanguage.Russian,
                    AdvisorLanguageSetting.English => AdvisorLanguage.English,
                    AdvisorLanguageSetting.Chinese => AdvisorLanguage.Chinese,
                    _ => AdvisorLanguage.Russian
                };
            }
            regressionSetting = AdvisorLanguageSetting.Auto;
            var setting = Setting;
            if (setting != AdvisorLanguageSetting.Auto)
            {
                return setting switch
                {
                    AdvisorLanguageSetting.Russian => AdvisorLanguage.Russian,
                    AdvisorLanguageSetting.Chinese => AdvisorLanguage.Chinese,
                    _ => AdvisorLanguage.English
                };
            }
            var gameLang = ReadGameLanguage();
            var uiCulture = CultureInfo.CurrentUICulture.Name;
            if (lastAutoResolved is { } resolvedCache &&
                string.Equals(gameLang, lastAutoGameLang, StringComparison.Ordinal) &&
                string.Equals(uiCulture, lastAutoUiCulture, StringComparison.Ordinal))
                return resolvedCache;
            var resolved = DetectLanguage(gameLang, uiCulture);
            lastAutoGameLang = gameLang;
            lastAutoUiCulture = uiCulture;
            lastAutoResolved = resolved;
            return resolved;
        }
    }

    // Spire Codex serves full Simplified Chinese catalogues, archetypes, pick-coach and
    // campfire metrics under lang=zhs, isolated on disk via *-{ApiLanguage}-v1.json.
    public static string ApiLanguage => Current switch
    {
        AdvisorLanguage.Russian => "rus",
        AdvisorLanguage.Chinese => "zhs",
        _ => "eng"
    };
    public static event Action? Changed;

    // Longer phrases are replaced first so a short word cannot damage a complete translation.
    // Single source of truth for English and Simplified Chinese so new entries cannot omit Chinese.
    internal static readonly (string Ru, string En, string Zh)[] Translations =
    [
        ("п.п. к победе против пропуска", "pp of win rate vs skipping", "pp 胜率（对比跳过）"),
        ("Скользкий мост: статистика Spire Codex здесь не используется — дольше держатся только забеги с запасом HP, поэтому у «Удержать равновесие» завышенный винрейт. Совет сравнивает карту, которую вы потеряете, со следующей случайной и ценой в HP.", "Slippery Bridge: Spire Codex statistics are not used here — only runs with HP to spare keep holding on, so “Hold On” shows an inflated win rate. The advice compares the card you would lose with the next random card and the HP price.", "滑脚木桥: 此处不使用 Spire Codex 统计数据——只有血量充裕的对局才会不断坚持，导致「再撑一会」胜率虚高。本建议会将你即将失去的牌与下一张随机牌及生命代价直接对比。"),
        ("совет недоступен: карта на кону не прочитана (статистика этого события искажена и не используется)", "no advice: the card at stake was not read (this event's statistics are biased and not used)", "暂无建议: 未能读取赌注卡牌（此事件统计存在幸存者偏差，已禁用）"),
        ("оцениваю карту на кону…", "valuing the card at stake…", "正在评估赌注卡牌…"),
        ("— базовая карта или проклятие: это бесплатное удаление", "— a starter card or a curse: this is a free removal", "— 基础牌或诅咒: 相当于免费删牌"),
        ("и так лучше удалить", "is better removed anyway", "本来也更适合移除"),
        ("— слабая для этой колоды (", "— weak for this deck (", "— 对本牌组偏弱（"),
        ("п.п. к порогу взятия: наградой вы бы её пропустили)", "pp vs the take threshold: you would skip it as a reward)", "pp 相对抓牌阈值: 若作为奖励也会跳过）"),
        ("не стоит платить HP за слабую карту", "not worth HP for a weak card", "不值得为弱牌支付生命值"),
        ("п.п. к порогу взятия, ключевая карта)", "pp vs the take threshold, key card)", "pp 相对抓牌阈值, 核心牌)"),
        ("— HP важнее карты", "— HP matters more than the card", "— 生命值比这张牌更重要"),
        ("не стоит: меньше половины HP перед следующими боями", "not worth it: below half HP before the next fights", "不值得: 后续战斗前生命值已不足一半"),
        ("— дальше держаться слишком дорого", "— holding on further costs too much", "— 继续坚持代价过高"),
        ("не стоит: цена растёт с каждой попыткой", "not worth it: the price grows with every try", "不值得: 每次尝试的生命代价都在递增"),
        ("— следующая карта в среднем не слабее", "— the next card is no weaker on average", "— 下一张牌平均并不比它弱"),
        ("— замена почти ничего не даёт", "— a swap gains almost nothing", "— 换牌几乎没有收益"),
        ("следующая карта случайная из", "the next card is random among", "下一张将随机抽自候选共"),
        ("базовые, проклятия и слабые —", "starters, curses and weak cards:", "基础牌、诅咒与弱牌占"),
        ("потеряете", "you lose", "将失去"),
        ("не стоит:", "not worth it:", "不值得:"),
        ("★ лучше", "★ better", "★ 更优"),
        ("не стоит", "not worth it", "不值得"),
        ("Статистика сообщества — только забеги версии игры", "Community statistics: runs of game version", "社区统计：仅限游戏版本"),
        ("п.п. к победе против среднего выбора у Древнего в акте", "pp of win rate vs the average Ancient pick in act", "pp 胜率（对比本幕先古之民平均选择）· Act"),
        ("забегов этого персонажа", "runs of this character", "场本角色对局"),
        ("забегов всех персонажей", "runs of all characters", "场全角色对局"),
        ("Реликвии Древнего сравниваются с другими выборами у Древнего в том же акте по корпусу 139 тыс. забегов: все эти забеги дошли до одной точки, поэтому выживание не завышает оценку.", "Ancient relics are compared with the other Ancient picks at the same act over a corpus of 139k runs: all those runs reached the same point, so survival does not inflate the value.", "先古之民遗物基于 13.9 万局样本，与同幕先古之民的其他选项对比: 所有样本均已抵达同一节点，因此不会因生存率虚高评分。"),
        ("синергия с реликвией", "relic synergy", "遗物协同"),
        ("Игровая фигура: каждая сила тянет карту", "Game Piece: every Power draws a card", "棋子: 每张能力牌抽一张牌"),
        ("Высохшая рука: сила делает карту в руке бесплатной", "Mummified Hand: a Power makes a card in hand free", "干瘪之手: 能力牌使手牌中一张牌费用变为 0"),
        ("Красная маска уже накладывает слабость на всех врагов", "Red Mask already applies Weak to all enemies", "红面具已对所有敌人施加虚弱"),
        ("Игроки в похожих ситуациях пропускали награду в", "Players in similar situations skipped this reward in", "相似局势下玩家跳过此奖励的比例为"),
        ("% случаев", "% of cases", "%"),
        ("Взять или пропустить", "Take or skip", "抓取或跳过"),
        ("нужно не меньше", "needs at least", "至少需要"),
        ("лучшая карта", "best card", "最佳卡牌"),
        ("п.п. к победе", "pp of win rate", "pp 净胜率"),
        ("уверенность высокая", "evidence high", "可信度高"),
        ("уверенность средняя", "evidence medium", "可信度中"),
        ("уверенность низкая", "evidence low", "可信度低"),
        ("п.п.", "pp", "pp"),
        ("выборы в похожих колодах", "picks in similar decks", "相似牌组中的抓牌偏好"),
        ("пока недостаточно данных для общей оценки", "not enough data for an overall score yet", "暂缺足够数据进行综合评分"),
        ("общая оценка", "overall score", "综合评分"),
        ("реликвия с прямой синергией", "relic with direct synergy", "有直接协同的遗物"),
        ("удаление базовой карты, если оно не лишает следующую важную покупку", "removing a starter card if it does not cost the next important purchase", "若不影响下一件关键购买，可移除基础牌"),
        ("зелье перед элитой/боссом", "a potion before an elite/boss", "精英战/Boss 战前备好药水"),
        ("уже копий:", "copies already:", "已有同名牌:"),
        ("В похожих билдах результат слабее", "Weaker result in similar builds", "在相似构筑中表现偏弱"),
        ("ВЫСОКИЙ ПРИОРИТЕТ: дополнительная энергия разгружает дорогую колоду; карты других цветов — осознанный риск", "HIGH PRIORITY: extra energy relieves an expensive deck; off-color cards are a conscious risk", "高优先级: 额外能量可缓解高费牌组压力；跨色牌是有意识的风险"),
        ("Ветка события", "Event option", "事件选项"),
        ("Карты не прочитаны.", "Cards were not read.", "未能读取卡牌。"),
        ("Колода не прочитана — показана общая оценка карт.", "The deck was not read; overall card scores are shown.", "未能读取牌组 — 仅显示卡牌综合评分。"),
        ("Контекст колоды:", "Deck context:", "牌组上下文:"),
        ("навыки/добор", "skills/draw", "技能/过牌"),
        ("Локальный анализ магазина: состояние забега не прочитано.", "Local shop analysis: the run state was not read.", "本地商店分析: 未能读取当前对局状态。"),
        ("Локальный анализ реликвий: состояние забега пока не прочитано.", "Local relic analysis: the run state has not been read yet.", "本地遗物分析: 暂未读取当前对局状态。"),
        ("Локальный анализ: состояние забега пока не прочитано.", "Local analysis: the run state has not been read yet.", "本地分析: 暂未读取当前对局状态。"),
        ("Локальный совет по вариантам:", "Local advice on the options:", "本地选项建议:"),
        ("Локальный совет по реликвиям:", "Local relic advice:", "本地遗物建议:"),
        ("Недостаточно похожих ранов", "Not enough similar runs", "相似对局样本不足"),
        ("Нейтральный вариант", "Neutral option", "中性选项"),
        ("Нет активного забега", "No active run", "当前没有进行中的对局"),
        ("Ожидание данных забега…", "Waiting for run data…", "正在等待对局数据…"),
        ("Поправка с учётом текущей колоды:", "Adjustment for the current deck:", "当前牌组修正:"),
        ("Приоритет покупки: 1) закрыть", "Purchase priority: 1) cover", "购买优先级: 1) 补足"),
        ("Проверьте точные HP/золото/проклятия в тексте события: для таких веток общая статистика не является доказательством лучшего выбора.", "Check the exact HP/gold/curses in the event text: for such options general statistics do not prove the best choice.", "请核对事件文本中的具体生命/金币/诅咒代价: 对此类分支，整体统计不能直接证明哪项最优。"),
        ("Пропуск: разумен, если ни один вариант не закрывает текущую потребность или только размывает колоду.", "Skip: reasonable if no option covers the current need or it only dilutes the deck.", "跳过: 若所有选项均未满足当前需求或只会稀释牌组，跳过是合理选择。"),
        ("Слабый сигнал — мало выборок", "Weak signal: few samples", "信号较弱 — 样本量不足"),
        ("Состояние забега не прочитано.", "The run state was not read.", "未能读取对局状态。"),
        ("признаков", "features", "项标签"),
        ("Часто усиливает похожий билд", "Often strengthens a similar build", "常能强化相似构筑"),
        ("берите только если награда окупает проклятие и есть способ удалить его", "take only if the reward pays for the curse and you can remove it", "仅当奖励足以弥补诅咒且有办法移除时才拿"),
        ("высокий приоритет, если в колоде есть дорогие карты; проверьте цену/негативный эффект", "high priority if the deck has expensive cards; check the price/drawback", "若牌组中有高费牌则优先级高；注意价格与负面效果"),
        ("данных достаточно", "enough data", "数据充足"),
        ("данных мало", "little data", "数据较少"),
        ("данных много", "plenty of data", "数据丰富"),
        ("даёт быстрый урон для Act 1 и элит", "gives fast damage for Act 1 and elites", "为 Act 1 与精英战提供前置输出"),
        ("даёт темп, если есть дорогие карты", "gives tempo if there are expensive cards", "牌组有高费牌时可提供节奏"),
        ("закрывает дефицит защиты", "covers the defense gap", "弥补防御缺口"),
        ("блока)", "block)", "格挡)"),
        ("закрывает защиту и снижает риск перед элитами", "covers defense and lowers the risk before elites", "补足防御并降低精英战前风险"),
        ("золото особенно ценно перед ближайшим магазином", "gold is especially valuable before the next shop", "即将进商店时金币尤为宝贵"),
        ("маршрут и ближайшая угроза пока не прочитаны", "route and nearest threat have not been read yet", "路线与近期威胁暂未读取"),
        ("не распознано", "not recognized", "未识别"),
        ("нет данных", "no data", "暂无数据"),
        ("низкий HP: избегайте риска без сильной компенсации", "low HP: avoid risk without strong compensation", "低生命值: 无强力补偿时避免冒险"),
        ("оцените немедленную цену и то, закрывает ли награда текущую потребность", "weigh the immediate cost and whether the reward covers the current need", "评估眼下代价以及奖励是否满足当前需求"),
        ("повышает стабильность розыгрыша ключевых карт", "makes key cards more consistent to play", "提高核心牌上手稳定性"),
        ("полезна при нехватке блока и низком HP", "useful when short on block and at low HP", "缺格挡或低生命时很有用"),
        ("помогает с затяжными боями и боссом", "helps in long fights and against the boss", "有助于持久战与 Boss 战"),
        ("предел", "cap", "上限"),
        ("рекомендуется, если улучшение «Вмятина → Пролом» даёт повторное наложение Уязвимости; особенно ценно при уже собранном направлении Уязвимости", "recommended if the Dent → Breach upgrade reapplies Vulnerable; especially valuable when the deck already builds around Vulnerable", "若「痛击 → 破击」升级可再次施加易伤则推荐；已有易伤体系时尤为实用"),
        ("роль не определена по ID — оценивайте текст карты вручную", "role not determined by ID; judge the card text yourself", "未能按 ID 判定定位 — 请结合牌面描述自行判断"),
        ("сильнее до магазина или при ограниченном золоте", "stronger before a shop or when gold is short", "在商店前或金币紧缺时更强"),
        ("синергия/качество", "synergy/quality", "协同/单卡质量"),
        ("ситуативно: повторный выбор награды полезен, когда колода уже ищет конкретные карты; не закрывает дефицит немедленно", "situational: rerolling a reward helps when the deck already looks for specific cards; does not cover a gap right away", "视情况而定: 当牌组已在寻找特定组件时重骰奖励很有用；无法立刻补齐短板"),
        ("смешанный билд", "mixed build", "混合构筑"),
        ("сравните непосредственный эффект с ближайшей проблемой колоды", "compare the immediate effect with the deck's nearest problem", "将即时收益与牌组当前最大短板进行对比"),
        ("сравните с ближайшей элитой", "compare with the nearest elite", "结合即将面对的精英战考量"),
        ("сравните с потерей HP и альтернативной наградой", "compare with the HP loss and the alternative reward", "对比生命损失与另一项奖励"),
        ("средний приоритет: энергия сильна, но карты других цветов могут размыть уже выбранный архетип", "medium priority: energy is strong, but off-color cards can dilute the chosen archetype", "中等优先级: 额外能量很强，但跨色牌可能稀释已成型的流派"),
        ("усиливает добор и стабильность ключевых ходов", "improves draw and the consistency of key turns", "增强过牌与关键回合稳定性"),
        ("ценность зависит от синергии и возможной цены", "value depends on synergy and the possible cost", "价值取决于协同效应与潜在代价"),
        ("высокая", "high", "高"),
        ("средняя", "medium", "中"),
        ("низкая", "low", "低"),
        ("⚠ смерть", "⚠ lethal", "⚠ 致死"),
        ("Архетип сообщества: колода пока не похожа ни на один кластер.", "Community archetype: the deck does not resemble any cluster yet.", "社区流派: 当前牌组尚未接近任何已知聚类。"),
        ("Архетип сообщества (офлайн, по ключевым картам):", "Community archetype (offline, by key cards):", "社区流派（离线，按核心牌判定）:"),
        ("(такие колоды редко доживают до победы)", "(such decks rarely make it to a win)", "（此类牌组较少能撑到通关）"),
        ("Архетип сообщества:", "Community archetype:", "社区流派:"),
        ("Другие направления:", "Other directions:", "其他方向:"),
        ("Развитого направления рядом нет: берите карты по потребностям колоды.", "No developed direction is close: take cards by deck needs.", "附近暂无成熟流派方向: 按牌组当前需求拿牌即可。"),
        ("Цель — ближайшее развитое направление:", "Target, the closest developed direction:", "目标——最接近的成熟方向:"),
        ("ключевая карта архетипа", "archetype key card", "流派核心牌"),
        ("готовность", "readiness", "成型度"),
        ("Уже есть:", "Already have:", "已有:"),
        ("Ищите:", "Look for:", "寻找:"),
        ("реликвии:", "relics:", "遗物:"),
        ("гибрид", "hybrid", "混合"),
        ("доля", "share", "占比"),
        ("Метки на карте: ожидаемый урон и HP после узла по средним данным Spire Codex для этого акта; у костров — отдых или улучшение. Это средние значения: сильная колода теряет меньше.", "Map labels: expected damage and HP after the node from Spire Codex averages for this act; campfires show rest or upgrade. These are averages: a strong deck loses less.", "地图标注: 按 Spire Codex 本幕均值估算的预期战损与战后生命；休息处显示休息或升级。以上仅为平均值：强力牌组实际战损会更低。"),
        ("· ⚠ по средним потерям HP не хватает", "· ⚠ not enough HP at average damage", "· ⚠ 按平均战损计算生命不足"),
        ("(среднее Spire Codex для этого акта)", "(Spire Codex average for this act)", "（Spire Codex 本幕平均值）"),
        ("хватает — улучшение карты.", "is enough: upgrade a card.", "充足 — 升级卡牌。"),
        ("текущего HP.", "of current HP.", "当前生命。"),
        ("Опасные бои на пути:", "Dangerous fights on the path:", "沿途高危战斗:"),
        ("Другие первые шаги:", "Other first steps:", "其他首步选择:"),
        ("Маршрут до босса", "Route to the boss", "通往 Boss 路线"),
        ("проверено путей:", "paths checked:", "已评估路径数:"),
        ("Рекомендуемый:", "Recommended:", "推荐:"),
        ("Маршрут не прочитан.", "The route was not read.", "未能读取路线。"),
        ("Ожидаемый урон", "Expected damage", "预期战损"),
        ("HP к боссу", "HP at the boss", "见 Boss 时生命"),
        ("Костёр: отдых", "Campfire: rest", "休息处: 休息"),
        ("Костёр: HP", "Campfire: HP", "休息处: 生命"),
        ("BUILD ADVISOR · маршрут", "BUILD ADVISOR · route", "BUILD ADVISOR · 路线"),
        ("ценность", "value", "价值"),
        ("(ценность ниже на", "(value lower by", "(价值低"),
        ("Без боя.", "No fight.", "无战斗。"),
        ("бой", "fight", "战斗"),
        ("элита", "elite", "精英"),
        ("магазин", "shop", "商店"),
        ("сундук", "chest", "宝箱"),
        ("босс", "boss", "Boss"),
        ("Древний", "Ancient", "先古之民"),
        ("улучш.", "upgrade", "升级"),
        ("путь", "path", "路线"),
        ("— это оценка на момент выбора, а не причина исхода.", "— an estimate at the time of the choice, not the cause of the result.", "——这是选择当时的估值，并非胜负原因。"),
        ("поражений", "losses", "负场"),
        ("Сравнение побед и поражений появится после 3 побед и 3 поражений с записанными советами", "The wins vs losses comparison appears after 3 wins and 3 losses with recorded advice", "在记录至少 3 场胜利与 3 场失败的建议后，将显示胜负对比"),
        ("Выборы не уступали совету по оценке мода.", "No choice fell short of the advice by the mod's estimate.", "按模组评分，本局选择均未劣于建议。"),
        ("Выборов карт в этом забеге не записано.", "No card choices were recorded for this run.", "本局尚未记录选牌决策。"),
        ("По вашим забегам: совпадение с советом в победах", "Across your runs: agreement with advice in wins", "历史对局统计: 胜局建议采纳率"),
        ("в поражениях", "in losses", "败局中"),
        ("Всего по оценке мода:", "Total by the mod's estimate:", "模组估值合计:"),
        ("Крупнейшие расхождения:", "Largest divergences:", "最大分歧:"),
        ("Наград с картами:", "Card rewards:", "选牌奖励数:"),
        ("совпало с советом:", "matched the advice:", "与建议一致:"),
        ("Записано забегов:", "Runs recorded:", "已记录对局:"),
        ("средний этаж", "average floor", "平均楼层"),
        ("Разбор забега:", "Run review:", "本局复盘:"),
        ("BUILD ADVISOR · итог", "BUILD ADVISOR · summary", "BUILD ADVISOR · 总结"),
        ("Разбор забега: поражение", "Run review: defeat", "本局复盘: 失败"),
        ("Разбор забега: победа", "Run review: victory", "本局复盘: 胜利"),
        ("сейчас побед", "now wins", "当前胜场"),
        ("· побед ", "· wins ", "· 胜场 "),
        ("пропуск вместо", "skip instead of", "跳过 替代"),
        ("вместо пропуск (", "instead of skip (", "替代 跳过（"),
        ("пропусков", "skips", "跳过"),
        ("вместо", "instead of", "替代"),
        ("Лифт реликвий смещён длиной забега (поздние реликвии получают выжившие), но при выборе из нескольких реликвий смещение у всех одинаковое.", "Relic lift is biased by run length (survivors get late relics), but among relics offered together the bias is shared.", "遗物胜率提升受局内进度影响（只有存活到后期的对局才会拿到后期遗物），但在同屏多选一中所有选项承受相同的偏差。"),
        ("Статистика сообщества недоступна — оценка по ролям реликвий и колоде.", "Community statistics are unavailable; scores use relic roles and the deck.", "社区统计不可用 — 按遗物定位与当前牌组评分。"),
        ("Разница меньше 0,5 п.п.: выбирайте по плану колоды.", "The difference is under 0.5 pp: choose by your deck plan.", "差距小于 0.5 pp: 请按牌组规划选择。"),
        ("в последнем акте осталось мало магазинов", "few shops remain in the last act", "最后一幕剩余商店较少"),
        ("защищает перед опасным участком", "protects before a dangerous stretch", "在危险路段前提供保护"),
        ("к следующей", "over the next one", "领先次选"),
        ("Разбор лучшей:", "Best relic breakdown:", "最优项拆解:"),
        ("Реликвии не прочитаны.", "Relics were not read.", "未能读取遗物。"),
        ("средняя стоимость", "average cost", "平均费用"),
        ("выживаемость", "survival", "生存"),
        ("экономика", "economy", "经济"),
        ("Отдыхают в основном при низком HP, поэтому его лифт отрицательный; совет выше учитывает ваше HP и риск.", "Players mostly rest at low HP, so resting shows a negative lift; the advice above accounts for your HP and risk.", "玩家通常在低血量时才休息，因此休息的社区胜率提升为负；上方建议已结合你的生命值与后续风险。"),
        ("Совет: отдых и улучшение недоступны — сравните особые варианты по описанию.", "Advice: rest and upgrade are unavailable; compare the special options by their text.", "建议: 休息与升级均不可用 — 请按描述对比特殊选项。"),
        ("— HP ниже трети, следующий тяжёлый бой опасен.", "— HP is below a third, the next hard fight is dangerous.", "— 生命值低于三分之一，下一场硬仗很危险。"),
        ("Подходящей карты для улучшения не найдено.", "No suitable card to upgrade was found.", "未找到适合升级的卡牌。"),
        ("Лучшее улучшение, если HP хватает:", "Best upgrade if HP allows:", "若生命充足，最佳升级:"),
        ("Статистика сообщества (справочно):", "Community statistics (for reference):", "社区统计（仅供参考）:"),
        ("балла против", "points vs", "分，对比"),
        ("у улучшения", "for upgrading", "升级评分"),
        ("у отдыха", "for resting", "休息评分"),
        ("Совет: отдых", "Advice: rest", "建议: 休息"),
        ("Совет: улучшить", "Advice: upgrade", "建议: 升级"),
        ("отдых восстановит", "rest restores", "休息可回复"),
        ("риск следующих узлов", "risk of the next nodes", "后续节点风险"),
        ("HP не прочитано", "HP not read", "未能读取生命值"),
        ("при низком HP", "at low HP", "低血量时"),
        ("BUILD ADVISOR · костёр", "BUILD ADVISOR · campfire", "BUILD ADVISOR · 休息处"),
        ("Отдохнуть", "Rest", "休息"),
        ("Лечить", "Mend", "治疗"),
        ("Копать", "Dig", "挖掘"),
        ("Тренироваться", "Train", "锻炼"),
        ("Высидеть", "Hatch", "孵化"),
        ("Удвоить", "Clone", "复制"),
        ("Приготовить", "Cook", "烹饪"),
        ("Ковать", "Smith", "锻造"),
        ("Раздуть пламя", "Kindle", "点燃"),
        ("Лифт — насколько винрейт забегов, выбравших вариант, выше или ниже среднего по данным Spire Codex. Это корреляция: проверьте цену варианта (HP, золото, проклятия) для своей колоды.", "Lift shows how much higher or lower the win rate of runs that chose this option is, per Spire Codex. It is a correlation: check the option's cost (HP, gold, curses) for your deck.", "胜率提升表示按 Spire Codex 数据，选该分支的对局胜率高于或低于均值多少。这仅反映相关性: 请结合牌组评估选项代价（生命、金币、诅咒）。"),
        ("Статистики по этому событию нет — показаны локальные подсказки.", "No statistics for this event; local hints are shown.", "该事件暂无统计数据 — 显示本地提示。"),
        ("Ветки события:", "Event options:", "事件分支:"),
        ("винрейт", "win rate", "胜率"),
        ("выбирают", "chosen by", "选择率"),
        ("реликвия", "relic", "遗物"),
        ("брать: впереди опасный участок", "take: a dangerous stretch is ahead", "拿取: 前方路段危险"),
        ("брать: есть свободный слот", "take: a slot is free", "拿取: 有空余药水栏位"),
        ("можно пропустить: слабое зелье", "can skip: weak potion", "可跳过: 药水较弱"),
        ("слоты заняты: не лучше текущих зелий", "slots full: not better than held potions", "栏位已满: 不优于当前药水"),
        ("заменить", "replace", "替换"),
        ("используют", "used in", "使用率"),
        ("статистики нет", "no statistics", "暂无统计"),
        ("Слоты зелий не прочитаны.", "Potion slots were not read.", "未能读取药水栏位。"),
        ("Слоты зелий:", "Potion slots:", "药水栏位:"),
        ("BUILD ADVISOR · награды", "BUILD ADVISOR · rewards", "BUILD ADVISOR · 奖励"),
        ("Зелья", "Potions", "药水"),
        ("База (статистика сообщества):", "Baseline (community statistics):", "基准分（社区统计）:"),
        ("Потребности колоды", "Deck needs", "牌组需求"),
        ("Архетип и синергия", "Archetype and synergy", "流派与协同"),
        ("Копии и размер колоды", "Copies and deck size", "重复与牌组规模"),
        ("Акт и босс", "Act and boss", "幕数与 Boss"),
        ("Улучшение", "Upgrade", "升级"),
        ("Личное и похожие ситуации", "Personal and similar situations", "个人偏好与相似局势"),
        ("Прочее", "Other", "其他"),
        ("Граница шкалы и округление:", "Scale limit and rounding:", "量表上下限与取整:"),
        ("Итог:", "Result:", "总计:"),
        ("Лифт сообщества:", "Community lift:", "社区胜率提升:"),
        ("п.п. по", "pp over", "pp（基于"),
        ("выборам", "picks", "次选择）"),
        ("ограничение другого архетипа", "other archetype cap", "非本流派上限"),
        ("похожие ситуации", "similar situations", "相似局势"),
        ("Статистика сообщества недоступна — оценка по каталогу карт и локальной модели.", "Community statistics are unavailable; scores use the card catalogue and the local model.", "社区统计不可用 — 仅依据卡牌图鉴与本地模型评分。"),
        ("ваша поправка из tier-overrides.json", "your tier-overrides.json correction", "来自 tier-overrides.json 的个人修正"),
        ("ваша поправка", "your correction", "个人修正"),
        ("улучшенная версия", "upgraded version", "已升级版本"),
        ("⚠ СМЕРТЕЛЬНО — этот вариант убьёт персонажа: ", "⚠ LETHAL — this option will kill the character: ", "⚠ 致命 — 此选项会导致角色死亡: "),
        ("Офлайн-режим: мод не обращается к сети и использует сохранённую статистику и локальную модель. Pick Coach и загрузка картинок отключаются.", "Offline mode: the mod makes no network requests and uses saved statistics and the local model. Pick Coach and image downloads are turned off.", "离线模式: 模组不访问网络，仅使用已缓存统计与本地模型，并关闭 Pick Coach 与卡图下载。"),
        ("Автовыбор", "Auto-pick", "自动抓牌"),
        ("Офлайн", "Offline", "离线"),
        ("после покупки останется", "left after buying:", "购买后剩余"),
        ("не хватает", "short by", "还差"),
        ("цена", "price", "价格"),
        ("Автовыбор на экранах событий отключён: мод не подтверждает выбор и не мешает выбрать несколько карт.", "Auto-pick is disabled on event screens: the mod does not confirm the choice or interfere with selecting multiple cards.", "事件选牌界面已禁用自动抓牌: 模组不会自动确认，也不会干扰多选。"),
        ("Высокая оценка означает лучший выбор именно для этой цели.", "A higher score means a better choice for this specific event action.", "分数越高表示越适合当前事件操作目标。"),
        ("чем выше оценка, тем выгоднее преобразовать карту", "a higher score means this card is a better transformation target", "分数越高，越适合将此牌变化"),
        ("чем выше оценка, тем выгоднее заменить карту", "a higher score means this card is a better replacement target", "分数越高，越适合将此牌替换"),
        ("чем выше оценка, тем выгоднее удалить карту", "a higher score means this card is a better removal target", "分数越高，越适合将此牌移除"),
        ("приоритет улучшения без увеличения колоды", "upgrade priority without increasing deck size", "不膨胀牌组情况下的升级优先级"),
        ("ценность усиления выбранной карты", "value of improving the selected card", "强化所选卡牌的价值"),
        ("BUILD ADVISOR · выбор в событии", "BUILD ADVISOR · event card choice", "BUILD ADVISOR · 事件选牌"),
        ("Выберите одну карту.", "Choose one card.", "请选择 1 张牌。"),
        ("Выберите от", "Choose from", "请选择"),
        ("до", "to", "至"),
        ("карт.", "cards.", "张牌。"),
        ("получение карт", "gain cards", "获取卡牌"),
        ("выбор карты из колоды", "choose a card from the deck", "从牌组选牌"),
        ("преобразование", "transformation", "变化"),
        ("зачарование", "enchantment", "附魔"),
        ("удаление", "removal", "移除"),
        ("Цель:", "Goal:", "目标:"),
        ("Событие", "Event", "事件"),
        ("Набор", "Bundle", "组合"),
        ("Автоматически берёт карту только при высокой уверенности, явном преимуществе и когда пропуск хуже. Не выбирает спорные варианты.", "Automatically picks a card only with high confidence, a clear lead, and when skipping is worse. Ambiguous choices are never auto-picked.", "仅在高可信度、优势明显且不如跳过时自动拿牌；有争议的选项绝不自动选择。"),
        ("Текущие рекомендации автоматически заменятся при появлении новой награды, события или магазина.", "The recommendations will update automatically when a new reward, event, or shop appears.", "出现新的奖励、事件或商店时，当前建议会自动更新。"),
        ("Список учитывает вашу колоду и выбранный архетип. Измените архетип сверху и нажмите «Обновить».", "The list reflects your deck and selected archetype. Change the archetype above and press Refresh.", "列表已结合你的牌组与所选流派。可在上方切换流派后点击「刷新」。"),
        ("Личный профиль: данных пока нет — он начнёт работать после нескольких выборов.", "Personal profile: no data yet — it will start working after several choices.", "个人档案: 暂无数据 — 完成数次选择后将自动生效。"),
        ("Если сеть недоступна, совет будет рассчитан по локальной модели.", "If the network is unavailable, advice will be calculated by the local model.", "若网络不可用，将使用本地模型计算建议。"),
        ("Направление колоды: вручную или автоматически", "Deck direction: manual or automatic", "牌组方向: 手动指定或自动识别"),
        ("Прочитать текущее состояние забега заново", "Read the current run state again", "重新读取当前对局状态"),
        ("Каталог карт загружается…", "Loading card catalog…", "正在加载卡牌图鉴…"),
        ("Ожидание данных текущего забега…", "Waiting for current run data…", "正在等待当前对局数据…"),
        ("Загрузка общей статистики карт…", "Loading aggregate card statistics…", "正在加载卡牌社区统计…"),
        ("Нет карт с такими фильтрами.", "No cards match these filters.", "没有符合筛选条件的卡牌。"),
        ("Автовыбор лучшей карты", "Auto-pick best card", "自动选取最佳卡牌"),
        ("Карты для поиска", "Card Search", "卡牌检索"),
        ("Анализ забега", "Run Analysis", "对局分析"),
        ("Искать карты", "Card Search", "检索卡牌"),
        ("Оценка вариантов", "Card options", "选项评分"),
        ("BUILD ADVISOR · карты", "BUILD ADVISOR · cards", "BUILD ADVISOR · 卡牌"),
        ("План следующих действий", "Next-action plan", "后续行动规划"),
        ("Вероятность пропуска", "Skip probability", "跳过概率"),
        ("похожие решения чаще указывают на пропуск", "similar decisions more often indicate skipping", "相似局势更倾向于跳过"),
        ("похожие решения чаще указывают на выбор карты", "similar decisions more often indicate taking a card", "相似局势更倾向于拿牌"),
        ("Уверенность", "Confidence", "可信度"),
        ("уверенный автовыбор", "confident auto-pick", "高把握自动抓牌"),
        ("умеренная уверенность", "moderate confidence", "中等把握"),
        ("спорный выбор", "uncertain choice", "存在争议"),
        ("нет оценки", "not evaluated", "暂无评分"),
        ("варианты не прочитаны", "options were not read", "未能读取选项"),
        ("мало данных", "limited data", "数据较少"),
        ("совет опирается в основном на локальную модель", "advice relies mainly on the local model", "建议主要基于本地模型"),
        ("варианты близки или пропуск остаётся конкурентным", "options are close or skipping remains competitive", "各选项接近，或跳过依然有竞争力"),
        ("преимущество лучшего варианта", "best-option lead", "最佳选项领先幅度"),
        ("диапазон модели", "model range", "模型区间"),
        ("Сравнение действий", "Action comparison", "行动对比"),
        ("сохранить золото", "save gold", "保留金币"),
        ("не покупать карту", "do not buy a card", "不购买卡牌"),
        ("купить", "buy", "购买"),
        ("костёр", "campfire", "休息处"),
        ("отдых", "rest", "休息"),
        ("Риск следующих 3 узлов", "Risk over the next 3 nodes", "后续 3 个节点风险"),
        ("Прогноз ближайших 3 узлов", "Next-3-node forecast", "后续 3 个节点预测"),
        ("диапазон", "range", "区间"),
        ("калиброванная", "calibrated", "已校准"),
        ("ограниченная", "limited", "受限"),
        ("маршрут не выбран", "route not selected", "未选择路线"),
        ("модель недоступна", "model unavailable", "模型不可用"),
        ("Варианты", "Routes", "分支路线"),
        ("Следующий узел", "Next node", "下一节点"),
        ("Маршрут", "Route", "路线"),
        ("босс ещё неизвестен", "boss unknown", "Boss 尚未知晓"),
        ("маршрут прочитан; профиль босса ещё неизвестен", "route read; boss profile is still unknown", "已读取路线；Boss 特征尚未知晓"),
        ("Приоритеты", "Priorities", "优先级"),
        ("Ближайший босс", "Upcoming boss", "即将面对的 Boss"),
        ("Ближайшая угроза", "Nearest threat", "近期威胁"),
        ("бой с несколькими целями требует темпа и устойчивости", "a multi-target fight requires tempo and resilience", "多目标战斗需要节奏与续航能力"),
        ("затяжной бой проверяет рост силы и стабильность колоды", "a long fight tests scaling and deck consistency", "持久战考验牌组后期成长与稳定性"),
        ("помехи и давление требуют стабильных рук", "disruption and pressure require consistent hands", "干扰与高压需要稳定的手牌运转"),
        ("универсальная подготовка к неизвестному профилю боя", "general preparation for an unknown fight profile", "针对未知战斗特征的通用准备"),
        ("массовый урон", "area damage", "群体伤害"),
        ("не меняет колоду", "does not change the deck", "不改变牌组"),
        ("ценность карты относительно пропуска", "card value relative to skipping", "单卡相对跳过的价值"),
        ("улучшает качество добора", "improves draw quality", "提升抽牌质量"),
        ("усиливает существующую карту без увеличения колоды", "improves an existing card without growing the deck", "在不膨胀牌组的前提下强化现有牌"),
        ("снижает риск ближайшего участка", "reduces near-term risk", "降低近期路段风险"),
        ("сохраняет будущую гибкость", "preserves future flexibility", "保留后续灵活度"),
        ("оценка", "score", "评分"),
        ("отрыв", "lead", "领先"),
        ("нет очевидной цели", "no clear target", "暂无明显目标"),
        ("решать по ближайшему бою", "decide based on the next fight", "视下一场战斗而定"),
        ("сохранять золото на удаление слабой карты", "save gold to remove a weak card", "保留金币用于移除弱牌"),
        ("сохранять золото, если покупка не закрывает явную потребность", "save gold unless a purchase covers a clear need", "若购买无法补齐明显短板则保留金币"),
        ("награда не прочитана", "reward was not read", "未能读取奖励"),
        ("улучшить", "upgrade", "升级"),
        ("удалить", "remove", "移除"),
        ("взять", "take", "拿取"),
        ("Личный профиль", "Personal profile", "个人档案"),
        ("Совет полезен", "Advice was useful", "建议有用"),
        ("Совет сомнителен", "Advice was questionable", "建议存疑"),
        ("Любая редкость", "Any rarity", "任意稀有度"),
        ("Любая метка", "Any tier", "任意评级"),
        ("Все типы", "All types", "全部类型"),
        ("По оценке", "By score", "按评分"),
        ("По стоимости", "By cost", "按费用"),
        ("По названию", "By name", "按名称"),
        ("Необычная", "Uncommon", "罕见"),
        ("Обычная", "Common", "普通"),
        ("Редкая", "Rare", "稀有"),
        ("Базовая", "Basic", "基础"),
        ("Особая", "Special", "特殊"),
        ("Неизвестная", "Unknown", "未知"),
        ("Контекст не определён", "Context not identified", "未识别上下文"),
        ("Направление", "Direction", "构筑方向"),
        ("Пропустить", "Skip", "跳过"),
        ("Сейчас нужно", "Current need", "当前急需"),
        ("Сейчас важнее", "Current priority", "当前优先"),
        ("Колода", "Deck", "牌组"),
        ("Реликвии", "Relics", "遗物"),
        ("Реликвий", "relics", "遗物"),
        ("Карты", "Cards", "卡牌"),
        ("карт", "cards", "张牌"),
        ("стоимость", "cost", "费用"),
        ("золото", "gold", "金币"),
        ("этаж", "floor", "楼层"),
        ("Архетип", "Archetype", "流派"),
        ("Масштабирование", "Scaling", "后期成长"),
        ("Стабильность", "Consistency", "稳定性"),
        ("Темп", "Tempo", "节奏"),
        ("Совет", "Advice", "建议"),
        ("Метки", "Tags", "标签"),
        ("Закрыть", "Close", "关闭"),
        ("Обновить", "Refresh", "刷新"),
        ("Найдено", "Found", "已找到"),
        ("Атака", "Attack", "攻击"),
        ("Навык", "Skill", "技能"),
        ("Талант", "Power", "能力"),
        ("Авто", "Auto", "自动"),
        ("Сила", "Strength", "力量"),
        ("Истощение", "Exhaust", "消耗"),
        ("Саморанение", "Self-damage", "自伤"),
        ("Уязвимость", "Vulnerable", "易伤"),
        ("Блок", "Block", "格挡"),
        ("Яд", "Poison", "中毒"),
        ("Заточки", "Shivs", "小刀"),
        ("Сброс", "Discard", "弃牌"),
        ("Молнии", "Lightning", "闪电"),
        ("Мороз", "Frost", "冰霜"),
        ("Фокус", "Focus", "集中"),
        ("Нулевая стоимость", "Zero-cost", "0 费"),
        ("Бесцветные карты", "Colorless Cards", "无色牌"),
        ("Звёзды", "Stars", "辉星"),
        ("Кузня", "Forge", "铸造"),
        ("Души", "Souls", "灵魂"),
        ("Гибель", "Doom", "灾厄"),
        ("Призыв", "Summons", "召唤"),
        ("Синергия", "Synergy", "协同"),
        ("Дубликат", "Duplicate", "重复"),
        ("Большая колода", "Large deck", "大牌组"),
        ("Поздняя ценность", "Late-game value", "后期价值"),
        ("Лучший выбор", "Best choice", "最佳选择"),
        ("Не рекомендуется", "Not recommended", "不推荐"),
        ("Закрывает слабость", "Covers a weakness", "补足短板"),
        ("быстрый урон", "front-loaded damage", "前置伤害"),
        ("защита", "defense", "防御"),
        ("добор", "draw", "过牌"),
        ("энергия", "energy", "能量"),
        ("урон", "damage", "伤害"),
        ("победы", "wins", "胜利"),
        ("данные", "data", "数据"),
        ("обновлено вручную", "manually refreshed", "已手动刷新"),
        ("Сортировка: приоритет", "Sort: priority", "排序: 优先级"),
        ("Сортировка: польза колоде", "Sort: deck value", "排序: 牌组收益"),
        ("Сортировка: надёжность", "Sort: confidence", "排序: 可信度"),
        ("Сортировка: редкость", "Sort: rarity", "排序: 稀有度"),
        ("Текущий забег ещё не прочитан. Закройте окно, откройте карту и повторите попытку.", "The current run has not been read yet. Close the window, open the map, and try again.", "尚未读取当前对局。请关闭窗口，打开地图后再试。"),
        ("Не удалось открыть каталог", "Could not open the catalog", "无法打开卡牌图鉴"),
        ("Нажмите «Искать карты», чтобы повторить.", "Press Card Search to try again.", "请点击「检索卡牌」重试。"),
        ("Справочник меток", "Tag Reference", "标签手册"),
        ("Поиск по названию или описанию…", "Search by name or description…", "按名称或描述搜索…"),
        ("Все категории", "All categories", "全部分类"),
        ("История изменений пока пуста.", "No recent changes yet.", "暂无近期变更记录。"),
        ("Последние изменения", "Recent changes", "近期变更"),
        ("Оценки — диагностические ориентиры, а не гарантия исхода боя. Низкий показатель показывает, что именно стоит исправлять следующей наградой или покупкой.", "Scores are diagnostic guidance, not a guarantee of combat results. A low metric shows what to improve with the next reward or purchase.", "评分仅作诊断参考，不保证战斗结果。偏低的指标提示你下一次奖励或商店购买应优先补强哪里。"),
        ("Не удалось прочитать ID предложенных карт. Локальный совет появится, когда игра отдаст модели карт.", "Could not read the offered card IDs. Local advice will appear when the game exposes the card models.", "未能读取候选卡牌 ID。待游戏提供卡牌模型后将显示本地建议。"),
        ("Сетевые данные недоступны — показан локальный совет.", "Network data is unavailable — showing local advice.", "网络数据不可用 — 已显示本地建议。"),
        ("База — общая сила карты по статистике и нашей модели. Поправки в скобках показывают влияние именно на текущую колоду.", "Base is the card's general strength from community statistics and our model. Parenthesized adjustments show its effect on this deck.", "基准分代表统计数据与模型给出的单卡通用强度；括号内修正值体现它对当前牌组的具体影响。"),
        ("Похожие победные колоды ещё проверяются…", "Checking similar winning decks…", "正在比对相似通关牌组…"),
        ("Похожая победная колода не найдена — использована базовая модель.", "No similar winning deck was found — using the base model.", "未找到相似通关牌组 — 使用基础模型。"),
        ("Найдена похожая победная колода", "Similar winning deck found", "找到相似通关牌组"),
        ("сравнено вариантов", "options compared", "已对比选项数"),
        ("разумно, если лучший вариант не закрывает потребность.", "reasonable if the best option does not cover a need.", "若最佳选项未满足当前需求，可考虑跳过。"),
        ("обычно хуже лучшего варианта.", "usually worse than the best option.", "通常不如直接拿最佳选项。"),
        ("брали раньше", "picked before", "此前抓过"),
        ("База", "Base", "基准分"),
        ("поправка текущей колоды", "current deck adjustment", "当前牌组修正"),
        ("нужна защита", "defense needed", "需要防御"),
        ("Сомнительно", "Doubtful", "存疑"),
        ("Полезно", "Useful", "有用"),
        ("меньше порога пользы", "below the usefulness threshold", "低于有用阈值"),
        ("Лучше пропустить", "Better skip", "建议跳过"),
        ("Возьмите", "Take", "拿取"),
        ("нужно:", "needs:", "需求:"),
        ("архетип:", "archetype:", "流派:"),
        ("Лучшая покупка", "Best buy", "最佳购买"),
        ("Золото:", "Gold:", "金币:"),
        ("подробный план покупок ниже", "the full shopping plan is below", "详细购买规划见下方"),
        ("Подробный разбор", "Detailed breakdown", "详细拆解"),
        ("Преобразовать", "Transform", "变化"),
        ("Зачаровать", "Enchant", "附魔"),
        ("Выбрать", "Choose", "选择"),
        ("тир", "tier", "评级"),
        ("Команда:", "Team:", "队伍:"),
        ("Команда", "Team", "队伍"),
        ("защита напарника", "teammate protection", "保护队友"),
        ("усиление напарника", "teammate boost", "强化队友"),
        ("атаки напарников", "teammates' attacks", "队友攻击联动"),
        ("архетип напарника", "teammate's archetype", "队友流派"),
        ("роль:", "role:", "定位:"),
        ("универсал", "all-rounder", "全能"),
        ("поддержка", "support", "辅助"),
        ("ОЗ", "HP", "生命"),
        ("Латоносец", "Ironclad", "铁甲战士"),
        ("Безмолвная", "Silent", "静默猎手"),
        ("Наследник", "Regent", "储君"),
        ("Призывающая", "Necrobinder", "亡灵契约师"),
        ("усиление к поздней игре", "late-game scaling", "后期成长"),
        ("нужен добор", "draw needed", "需要过牌"),
        ("даёт энергию", "provides energy", "提供能量"),
        ("дорогая при нехватке энергии", "expensive while energy-starved", "缺能量时费用偏高"),
        ("сложность разыгрывания", "play difficulty", "打出难度"),
        ("подготовка к боссу", "boss preparation", "备战 Boss"),
        ("синергия архетипа", "archetype synergy", "流派协同"),
        ("не подходит выбранному архетипу", "does not fit selected archetype", "不契合所选流派"),
        ("конфликт с ручным архетипом", "conflicts with manual archetype", "与手动指定流派冲突:"),
        ("похожие победные колоды", "similar winning decks", "相似通关牌组"),
        ("ваша история выборов", "your choice history", "你的选牌历史"),
        ("с учётом истории забегов", "using run history", "结合对局历史"),
        ("по структуре колоды", "from deck structure", "按牌组结构"),
        ("размер колоды", "deck size", "牌组规模"),
        ("ценность в акте", "value in Act", "本幕价值 · Act"),
        ("несколько структурных минусов", "multiple structural penalties", "多项结构减分"),
        ("дубликат, размер колоды и поздняя ценность усиливают друг друга", "duplicate, deck size, and late-game value compound", "重复牌、牌组规模与后期价值叠加惩罚"),
        ("нейтральна к текущим потребностям", "neutral to current needs", "对当前需求呈中性"),
        ("граница шкалы", "score boundary", "量表边界"),
        ("карта другого архетипа", "off-archetype card", "其他流派牌"),
        ("После выбора", "After pick", "拿牌后"),
        ("закрывает", "covers", "补足"),
        ("ср. стоимость", "avg. cost", "平均费用"),
        ("архетип ещё не определён", "archetype not identified yet", "流派尚未确定"),
        ("выбран вручную", "selected manually", "手动指定"),
        ("модель карты не найдена", "card model not found", "未找到卡牌模型"),
        ("План магазина", "Shop plan", "商店规划"),
        ("Бюджет", "Budget", "预算"),
        ("Золото не прочитано.", "Gold was not read.", "未能读取金币。"),
        ("Удаление: высокий приоритет — колода уже большая, базовая карта снижает качество добора.", "Removal: high priority — the deck is already large and a starter card reduces draw quality.", "删牌: 高优先级 — 牌组已偏大，基础牌会降低抽牌质量。"),
        ("Удаление: средний приоритет; не жертвуйте ключевой покупкой без явного слабого базового слота.", "Removal: medium priority; do not sacrifice a key purchase without a clearly weak starter slot.", "删牌: 中等优先级；无明显多余基础牌位时，不要为此牺牲关键购买。"),
        ("Карты (лучшее соотношение пользы и цены)", "Cards (best value for cost)", "卡牌（最佳性价比）"),
        ("Зелья: берите перед элитой/боссом, если они закрывают текущий риск; иначе сохраните золото на ключевую покупку.", "Potions: buy before an elite/boss when they cover the current risk; otherwise save gold for a key purchase.", "药水: 精英战/Boss 战前若能化解当前风险可买；否则留金币买核心组件。"),
        ("Корзина: нет уверенной покупки с прочитанной ценой в текущий бюджет.", "Cart: no confident purchase with a known price fits the budget.", "购物篮: 当前预算内没有可确认价格的稳妥购买项。"),
        ("Корзина: лучше сохранить золото.", "Cart: saving gold is better.", "购物篮: 建议保留金币。"),
        ("Оптимальная корзина по текущей модели", "Optimal cart for the current model", "当前模型最优购物篮"),
        ("останется", "remaining", "剩余"),
        ("цена не прочитана", "price unavailable", "未能读取价格"),
        ("общая ценность по данным сообщества", "general value from community data", "社区数据综合价值"),
        ("решает дефицит энергии дорогой колоды", "solves an expensive deck's energy deficit", "缓解高费牌组能量缺口"),
        ("поддерживает выживаемость при низком HP", "supports survival at low HP", "低血量时提升生存能力"),
        ("улучшает экономику следующих магазинов", "improves economy in future shops", "改善后续商店经济"),
        ("История: локально", "History: local", "历史: 本地"),
        ("забегов", "runs", "局"),
        ("побед", "wins", "胜"),
        ("глобальный офлайн-приор", "global offline prior", "全局离线先验"),
        ("ориентир размера к этажу", "target size by floor", "该楼层参考牌数"),
        ("Личные результаты используются только при достаточной повторяемости наблюдений.", "Personal results are used only when observations are sufficiently repeatable.", "仅当个人样本具有足够可重复性时，才会纳入个人战绩权重。"),
        ("решений, подтверждено выборов", "decisions, confirmed picks", "次决策，已确认选牌"),
        ("чаще выбирались", "most frequently picked", "最常选择"),
        ("история временно недоступна", "history is temporarily unavailable", "历史记录暂不可用"),
        ("Профиль", "Profile", "轮廓"),
        ("атаки", "attacks", "攻击牌"),
        ("навыки", "skills", "技能牌"),
        ("таланты", "powers", "能力牌"),
        ("защита/выживаемость", "defense/survival", "防御/生存"),
        ("масштабирование под босса", "boss scaling", "针对 Boss 的后期成长"),
        ("добор/консистентность", "draw/consistency", "过牌/稳定性"),
        ("дополнительная энергия", "additional energy", "额外能量"),
        ("синергия и качество карт", "synergy and card quality", "协同与单卡质量"),
        ("Статистика сообщества", "Community statistics", "社区统计"),
        ("Загрузка общей статистики…", "Loading aggregate statistics…", "正在加载综合统计…"),
        ("Товары ещё загружаются — откройте совет через мгновение.", "Items are still loading — open advice again in a moment.", "商品仍在加载中 — 请稍后再打开建议。"),
        ("у похожих победных билдов", "in similar winning builds", "在相似通关构筑中出现率"),
        ("Среди ближайших победных билдов этих реликвий пока нет.", "These relics were not found in the closest winning builds.", "最接近的通关构筑中暂未包含这些遗物。"),
        ("совет будет рассчитан локально", "advice will be calculated locally", "将使用本地模型计算建议"),
        ("Анализ", "Analysis", "分析"),
        ("контекст", "context", "上下文"),
        ("неизвестно", "unknown", "未知"),
        ("копия", "copy", "重复牌 #"),
        ("ориентир", "target", "参考值"),
        ("Ближайшая угроза: маршрут и ближайшая угроза пока не прочитаны.", "Nearest threat: the route and upcoming threat have not been read yet.", "近期威胁: 路线与即将到来的威胁暂未读取。"),
        ("Перебор копий", "Too many copies", "重复过多"),
        ("Вне синергии", "Off-synergy", "体系外"),
        ("Эффективно", "Efficient", "高效"),
        ("Неэффективно", "Inefficient", "低效"),
        ("Дефект", "Defect", "故障机器人"),
        ("Базовые роли", "Core roles", "基础定位"),
        ("Непосредственная роль карты.", "The card's immediate role.", "卡牌的直接作用定位。"),
        ("Структура", "Structure", "构筑定位"),
        ("Положение карты в плане колоды.", "The card's place in the deck plan.", "卡牌在牌组规划中的位置。"),
        ("Вердикт", "Verdict", "评价"),
        ("Итоговая практическая пометка.", "Final practical verdict.", "最终实战建议标注。"),
        ("Кривая и размер", "Curve and size", "曲线与规模"),
        ("Стоимость, повторяемость и влияние на размер колоды.", "Cost, repeatability, and impact on deck size.", "费用、多张叠加以及对牌组厚度的影响。"),
        ("Фаза", "Run phase", "节奏阶段"),
        ("Ценность относительно этапа забега.", "Value for the current stage of the run.", "在当前对局阶段的价值。"),
        ("Свойства", "Properties", "卡牌词条"),
        ("Особые правила розыгрыша.", "Special play rules.", "特殊打出规则与属性。"),
        ("Ослабления", "Debuffs", "负面效果"),
        ("Наложение или использование отрицательного эффекта.", "Applies or exploits a negative effect.", "施加或利用负面状态。"),
        ("Архетипы", "Archetypes", "流派体系"),
        ("Основные механические направления персонажей.", "Core mechanical directions for each character.", "各角色的核心机制方向。"),
        ("Сферы", "Orbs", "充能球"),
        ("Создание, расход и усиление сфер.", "Orb generation, consumption, and amplification.", "充能球的生成、消耗与强化。"),
        ("Связи", "Relationships", "机制关联"),
        ("Создаёт ресурс или эффект.", "Creates a resource or effect.", "产生资源或效果。"),
        ("Получает выгоду от ресурса или эффекта.", "Benefits from a resource or effect.", "从资源或效果中获益。"),
        ("Увеличивает силу ресурса или эффекта.", "Amplifies a resource or effect.", "放大资源或效果的强度。"),
        ("Расширенные оси", "Extended axes", "扩展维度"),
        ("Точная связь механики: генерация, потребление, усиление, условие или награда.", "Precise mechanic link: generation, consumption, amplification, condition, or payoff.", "精准机制关联: 生成、消耗、强化、条件或收益。"),
        ("Ядро", "Core", "核心"),
        ("Ключевая карта", "Keystone", "核心引擎"),
        ("Финишер", "Finisher", "终结技"),
        ("Поддержание", "Sustain", "续航"),
        ("Мост архетипов", "Archetype bridge", "双流派桥梁"),
        ("В архетипе", "Archetype fit", "契合流派"),
        ("Заполнитель", "Filler", "过渡牌"),
        ("Рекомендуется", "Recommended", "推荐"),
        ("Ситуативно", "Situational", "视情况"),
        ("Стабильно", "Stable", "稳定"),
        ("Нестабильно", "Unstable", "不稳定"),
        ("Сложно разыгрывать", "Hard to play", "较难打出"),
        ("X-стоимость", "X-cost", "X 费"),
        ("Тяжёлая", "Heavy", "高费"),
        ("Много копий", "Many copies", "多张"),
        ("Полезная копия", "Useful copy", "有益复制"),
        ("Можно накапливать", "Stackable", "可叠加"),
        ("Размывает колоду", "Bloats deck", "稀释牌组"),
        ("Растёт с колодой", "Scales with deck", "随牌组膨胀变强"),
        ("Сохраняет энергию", "Carries energy", "留存能量"),
        ("Ранняя ценность", "Early value", "前期价值"),
        ("Взрывной эффект", "Burst", "爆发"),
        ("Высокая отдача", "High output", "高收益"),
        ("Низкая отдача", "Low output", "低收益"),
        ("Стартовая", "Starter", "初始"),
        ("Врождённая", "Innate", "固有"),
        ("Сохранение", "Retain", "保留"),
        ("Бесплотная", "Ethereal", "虚无"),
        ("Случайность", "Random", "随机"),
        ("Повторный розыгрыш", "Replay", "重放"),
        ("Возврат", "Return", "回手"),
        ("Поиск в стопке", "Pile search", "牌堆检索"),
        ("Создание карт", "Card generation", "衍生卡牌"),
        ("Статусы", "Statuses", "状态牌"),
        ("Много ударов", "Multi-hit", "多段伤害"),
        ("Слабость", "Weak", "虚弱"),
        ("Хрупкость", "Frail", "脆弱"),
        ("Хитрость", "Cunning", "奇巧"),
        ("Ловкость", "Dexterity", "敏捷"),
        ("Ковка", "Forge", "铸造"),
        ("Бесцветное создание", "Colorless creation", "无色衍生"),
        ("Генератор бесцветных", "Colorless generator", "无色生成"),
        ("Награда за создание", "Creation payoff", "衍生收益"),
        ("Контроль случайных карт", "Random-card control", "随机牌控制"),
        ("Нестабильность", "Volatile", "不稳定词条"),
        ("Ости", "Thorns", "荆棘"),
        ("Клинок лорда", "Lord's Blade", "君王之剑"),
        ("Удары", "Strikes", "打击体系"),
        ("Молния", "Lightning", "闪电"),
        ("Тьма", "Dark", "黑暗"),
        ("Плазма", "Plasma", "等离子"),
        ("Стекло", "Glass", "玻璃"),
        ("Ячейки сфер", "Orb slots", "充能球栏位"),
        ("Активация сфер", "Orb evoke", "激发充能球"),
        ("Генератор", "Producer", "生成器"),
        ("Потребитель", "Consumer", "消耗器"),
        ("Усилитель", "Amplifier", "放大器"),
        ("Награда", "Payoff", "收益"),
        ("Условие", "Condition", "条件"),
        ("Снижение стоимости", "Cost enabler", "减费"),
        ("Тип", "Type", "类型"),
        ("Повтор", "Replay", "重放"),
        ("По площади", "Area damage", "群体伤害"),
        ("Ослабление", "Debuff", "削弱"),
        ("Лечение", "Healing", "治疗"),
        ("золота", "gold", "金币"),
        ("Стиль: Пергамент", "Style: Parchment", "风格: 羊皮纸"),
        ("Стиль: Латоносец", "Style: Ironclad", "风格: 铁甲战士"),
        ("Стиль: Безмолвная", "Style: Silent", "风格: 静默猎手"),
        ("Стиль: Дефект", "Style: Defect", "风格: 故障机器人"),
        ("Стиль: Наследник", "Style: Regent", "风格: 储君"),
        ("Стиль: Призывающая", "Style: Necrobinder", "风格: 亡灵契约师"),
        ("п.п. к порогу взятия", "pp vs the take threshold", "pp 相对抓牌阈值"),
        ("Порог взятия: середина статистики", "Take threshold: the middle of the statistics is", "抓牌阈值: 统计中位数为"),
        ("п.п. лифта и поправка", "pp of lift, adjusted by", "pp 胜率提升，加上修正"),
        ("п.п. на акт, размер колоды и частоту пропусков; у этой карты", "pp for the act, deck size and skip frequency; this card has", "pp（按幕数、牌组大小与跳过率）；本牌"),
        ("п.п. с поправками колоды.", "pp with deck adjustments.", "pp（含牌组修正）。"),
        ("0 п.п. — порог: выше него карту стоит взять, ниже — лучше пропустить. Порог зависит от акта, размера колоды и того, как часто игроки в похожем положении пропускают награду.", "0 pp is the threshold: above it the card is worth taking, below it skipping is better. The threshold depends on the act, the deck size and how often players in a similar position skip the reward.", "0 pp 为抓牌阈值: 高于 0 建议拿取，低于 0 建议跳过。阈值取决于幕数、牌组厚度以及相似局势下玩家的跳过率。"),
        ("п.п. относительно типичной карты", "pp vs a typical card", "pp（对比典型牌）"),
        ("относительно типичной карты", "vs a typical card", "对比典型牌"),
        ("порог", "bar", "阈值"),
        ("при пороге", "with the bar at", "当前阈值"),
        ("Пропуск хуже: лучшая карта", "Skipping is worse: the best card", "跳过更亏: 最佳卡牌"),
        ("лишняя карта разбавляет колоду.", "an extra card dilutes the deck.", "多余的牌会稀释牌组。"),
        ("0 п.п. — карта, которую обычно берут в этом акте при таком размере колоды. Порог растёт, когда игроки в похожем положении обычно пропускают награду.", "0 pp is the card players usually take in this act at this deck size. The bar rises when players in a similar position usually skip the reward.", "0 pp 代表该幕、该牌组规模下通常值得拿取的基准线；当相似局势下玩家普遍选择跳过时，阈值会相应提高。"),
        ("Типичная карта в этой ситуации:", "Typical card in this situation:", "当前局势典型牌:"),
        ("п.п. лифта; без поправки у этой карты", "pp of lift; without the correction this card has", "pp 胜率提升；不计修正时本牌为"),
        ("явной цели для удаления нет — сохраните золото на покупку", "no clear removal target — save gold for a purchase", "暂无明显删牌目标 — 保留金币用于购买"),
        ("проклятие или статус в колоде — удаление почти всегда лучшая покупка", "a curse or status card in the deck — removal is almost always the best purchase", "牌组中有诅咒或状态牌 — 删牌几乎总是最优消费"),
        ("колода больше ориентира для этажа", "the deck is larger than the target for this floor", "牌组规模大于当前楼层参考值"),
        ("базовая карта снижает качество добора", "a starter card lowers draw quality", "基础牌降低了抽牌质量"),
        ("базовая карта слабее остальных, но колода ещё небольшая — удаляйте, если не жертвуете ключевой покупкой", "the starter card is weaker than the rest, but the deck is still small — remove it if it does not cost a key purchase", "基础牌弱于其余牌，但当前牌组仍不大 — 只要不牺牲关键购买即可移除"),
        ("Удаление карты:", "Card removal:", "移除卡牌:"),
        ("нет цели", "no target", "无目标"),
        ("золота отложено на удаление.", "gold reserved for removal.", "金币已预留用于删牌。"),
        ("(из них", "(of which", "(其中"),
        ("— на удаление).", "for removal).", "用于删牌)."),
        ("Оптимальная корзина по текущей модели:", "Optimal basket by the current model:", "当前模型最优购物篮:"),
        ("★ пропуск", "★ skip", "★ 跳过"),
        ("пропуск", "skip", "跳过"),
        ("Пропуск: награда ещё не оценена.", "Skip: the reward has not been rated yet.", "跳过: 该奖励尚未评分。"),
        ("Пропуск: 0 п.п. к победе.", "Skip: 0 pp of win rate.", "跳过: 0 pp 胜率。"),
        ("Лучше взять", "Better take", "建议拿取"),
        ("Совет: пропустить награду.", "Advice: skip the reward.", "建议: 跳过奖励。"),
        ("даёт", "gives", "提供"),
        ("— меньше порога пользы; лишняя карта разбавляет колоду.", "— below the usefulness threshold; an extra card dilutes the deck.", "— 低于有用阈值；多余的牌会稀释牌组。"),
        ("копать (лопата)", "dig (shovel)", "挖掘（铲子）"),
        ("тренировка (гиря)", "lift (girya)", "锻炼（壶铃）"),
        ("готовить (тесак)", "cook (meat cleaver)", "烹饪（切肉刀）"),
        ("клонировать карты", "clone cards", "复制卡牌"),
        ("высидеть яйцо", "hatch the egg", "孵化蛋"),
        ("разжечь свечу", "kindle the candle", "点燃蜡烛"),
        ("лечить союзника", "mend an ally", "治疗队友"),
        ("ловец снов: награда картой", "Dream Catcher: a card reward", "捕梦网: 获得卡牌奖励"),
        ("почтовый ящик: 2 зелья", "Tiny Mailbox: 2 potions", "小邮箱: 获得 2 瓶药水"),
        ("увлажнитель: +5 к макс. HP", "Stone Humidifier: +5 max HP", "石炉加湿器: +5 最大生命"),
        ("случайная реликвия — обычно сильнее среднего улучшения, особенно в начале забега", "a random relic — usually stronger than an average upgrade, especially early in the run", "随机遗物 — 通常强于平均升级收益，尤其是对局前期"),
        ("гиря уже поднята 3 раза", "the girya has already been lifted 3 times", "壶铃已举满 3 次"),
        ("+1 сила в каждом бою до конца забега (подъёмов осталось", "+1 Strength in every combat for the rest of the run (lifts left:", "本局剩余每场战斗 +1 力量 (剩余举重次数:"),
        ("); ценнее с большим числом атак", "); worth more with many attacks", "); 攻击牌越多价值越高"),
        ("удаляет 2 слабые карты и даёт +5 к макс. HP", "removes 2 weak cards and gives +5 max HP", "移除 2 张弱牌并获得 +5 最大生命"),
        ("удаляет 1 слабую карту, вторая — хорошая; +5 к макс. HP", "removes 1 weak card, the second one is good; +5 max HP", "移除 1 张弱牌，第二张是好牌；+5 最大生命"),
        ("в колоде нет слабых карт для удаления — потеряете хорошие", "the deck has no weak cards to remove — you would lose good ones", "牌组中没有可移除的弱牌 — 会失去好牌"),
        ("в колоде нет карт с зачарованием «Клон»", "no cards with the Clone enchantment in the deck", "牌组中没有带「克隆」附魔的牌"),
        ("карт(ы) с зачарованием «Клон»", "card(s) with the Clone enchantment", "张带「克隆」附魔的牌"),
        ("копирует", "copies", "复制"),
        ("питомец-реликвия на весь забег", "a pet relic for the whole run", "获得伴随整局的宠物遗物"),
        ("свеча погасла: +1 энергия на 5 боёв", "the candle is out: +1 energy for 5 combats", "蜡烛已熄灭: 接下来 5 场战斗 +1 能量"),
        ("свеча горит ещё", "the candle burns for", "蜡烛还能燃烧"),
        ("боёв — разжечь сейчас добавит", "more combats — kindling now adds", "场战斗 — 现在点燃可追加"),
        ("здоровье союзников не прочитано", "allies' HP not read", "未能读取队友生命值"),
        ("самый раненый союзник:", "most wounded ally:", "生命最低的队友:"),
        ("особый вариант — сравните по описанию", "special option — compare by its text", "特殊选项 — 请按说明比较"),
        ("у варианта", "for the option", "· 选项"),
        ("против", "vs", "vs"),
        ("балла", "points", "分"),
        ("Отдых также даёт:", "Resting also gives:", "休息还会获得:"),
        ("Варианты от реликвий:", "Options from relics:", "遗物提供的选项:"),
        ("Миниатюрная палатка: после выбора остальные варианты не блокируются — используйте все по порядку:", "Miniature Tent: choosing one option does not lock the others — use all of them in this order:", "微型帐篷: 选择后不会锁定其余选项 — 请按以下顺序全部使用:"),
        ("Совет:", "Advice:", "建议:"),
        ("нет карты для улучшения", "no card to upgrade", "没有可升级的卡牌"),
        ("Автоматически делает то, что советует панель: берёт рекомендованную карту или пропускает награду, в магазине покупает оптимальную корзину из плана.", "Does what the panel advises: takes the recommended card or skips the reward; in the shop buys the plan's optimal basket.", "自动执行面板建议: 拿取推荐卡牌或跳过奖励；在商店购买规划中的最优购物篮。"),
    ];

    public static string Text(string? value) => Translate(value, Current);

    internal static string Select(AdvisorLanguage language, string russian, string english, string chinese) => language switch
    {
        AdvisorLanguage.Russian => russian,
        AdvisorLanguage.English => english,
        AdvisorLanguage.Chinese => chinese,
        _ => english
    };

    internal static string Translate(string? value, AdvisorLanguage language)
    {
        if (string.IsNullOrEmpty(value) || language == AdvisorLanguage.Russian) return value ?? "";
        // Every dictionary key is Russian, so text without Cyrillic (server names in English,
        // numbers, already translated lines) needs no replacement pass at all.
        if (!value.Any(IsCyrillic)) return value;
        var sorted = TranslationsByLength ??= Translations.OrderByDescending(x => x.Ru.Length).ToArray();
        var result = value;
        var useChinese = language == AdvisorLanguage.Chinese;
        foreach (var (ru, en, zh) in sorted)
        {
            var target = useChinese && !string.IsNullOrEmpty(zh) ? zh : en;
            if (result.Contains(ru, StringComparison.OrdinalIgnoreCase)) result = ReplaceWords(result, ru, target);
        }
        return result;
    }

    // A key that starts or ends with a letter matches whole words only: "до" must not turn
    // "достаточно" into "toстаточно", "Тип" must not cut "архетип". Before 6.21 short keys
    // replaced fragments inside longer words.
    internal static string ReplaceWords(string text, string key, string replacement)
    {
        var checkStart = char.IsLetter(key[0]);
        var checkEnd = char.IsLetter(key[^1]);
        var builder = new System.Text.StringBuilder(text.Length);
        var position = 0;
        while (position < text.Length)
        {
            var index = text.IndexOf(key, position, StringComparison.OrdinalIgnoreCase);
            if (index < 0) break;
            var end = index + key.Length;
            var boundaryBefore = !checkStart || index == 0 || !char.IsLetter(text[index - 1]);
            var boundaryAfter = !checkEnd || end >= text.Length || !char.IsLetter(text[end]);
            builder.Append(text, position, index - position);
            builder.Append(boundaryBefore && boundaryAfter ? replacement : text.Substring(index, key.Length));
            position = end;
        }
        builder.Append(text, position, text.Length - position);
        return builder.ToString();
    }

    // Sorted once instead of on every call; Translate runs for each render and every second.
    private static (string Ru, string En, string Zh)[]? TranslationsByLength;
    private static bool IsCyrillic(char ch) => ch is >= '\u0400' and <= '\u04FF';

    public static void Set(AdvisorLanguage language) => Set(language switch
    {
        AdvisorLanguage.Russian => AdvisorLanguageSetting.Russian,
        AdvisorLanguage.Chinese => AdvisorLanguageSetting.Chinese,
        _ => AdvisorLanguageSetting.English
    });

    public static void Set(AdvisorLanguageSetting setting)
    {
        if (BuildAdvisor.Integration.BuildAdvisorRegression.IsRunning)
        {
            var previousSetting = regressionSetting;
            var previousEffective = Current;
            regressionSetting = setting;
            if (previousSetting != setting || previousEffective != Current) Changed?.Invoke();
            return;
        }
        var currentSetting = Setting;
        var previous = Current;
        if (selectedSetting == setting && currentSetting == setting) return;
        selectedSetting = setting;
        settingsChecked = true;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var temporary = SettingsPath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Settings(SettingsCode(setting))));
            File.Move(temporary, SettingsPath, true);
        }
        catch (Exception error) { GD.PrintErr("Build Advisor language settings: " + error.Message); }
        if (currentSetting != setting || previous != Current) Changed?.Invoke();
    }

    internal static string SettingsCode(AdvisorLanguage language) => language switch
    {
        AdvisorLanguage.Russian => "ru",
        AdvisorLanguage.English => "en",
        AdvisorLanguage.Chinese => "zh",
        _ => "en"
    };

    internal static string SettingsCode(AdvisorLanguageSetting setting) => setting switch
    {
        AdvisorLanguageSetting.Auto => "auto",
        AdvisorLanguageSetting.Russian => "ru",
        AdvisorLanguageSetting.English => "en",
        AdvisorLanguageSetting.Chinese => "zh",
        _ => "auto"
    };

    internal static AdvisorLanguage DetectLanguage(string? gameLang, string? uiCulture)
    {
        if (TryMatchLanguageCode(gameLang, out var fromGame)) return fromGame;
        if (TryMatchLanguageCode(uiCulture, out var fromUi)) return fromUi;
        return AdvisorLanguage.English;
    }

    internal static bool TryParseSettingsJson(string? json, out AdvisorLanguageSetting setting)
    {
        setting = AdvisorLanguageSetting.Auto;
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            var settings = JsonSerializer.Deserialize<Settings>(json);
            var normalized = settings?.Language?.Trim();
            if (string.Equals(normalized, "auto", StringComparison.OrdinalIgnoreCase))
            {
                setting = AdvisorLanguageSetting.Auto;
                return true;
            }
            if (!TryMatchLanguageCode(normalized, out var language)) return false;
            setting = language switch
            {
                AdvisorLanguage.Russian => AdvisorLanguageSetting.Russian,
                AdvisorLanguage.Chinese => AdvisorLanguageSetting.Chinese,
                _ => AdvisorLanguageSetting.English
            };
            return true;
        }
        catch { return false; }
    }

    internal static AdvisorLanguageSetting ResolveLanguageSetting(string? settingsJson) =>
        TryParseSettingsJson(settingsJson, out var persisted) ? persisted : AdvisorLanguageSetting.Auto;

    internal static AdvisorLanguage ResolveLanguage(string? settingsJson, string? gameLang, string? uiCulture) =>
        ResolveLanguageSetting(settingsJson) switch
        {
            AdvisorLanguageSetting.Russian => AdvisorLanguage.Russian,
            AdvisorLanguageSetting.English => AdvisorLanguage.English,
            AdvisorLanguageSetting.Chinese => AdvisorLanguage.Chinese,
            _ => DetectLanguage(gameLang, uiCulture)
        };

    internal static bool TryMatchLanguageCode(string? code, out AdvisorLanguage language)
    {
        var normalized = code?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            language = default;
            return false;
        }
        if (MatchesPrefix(normalized, "ru", "rus"))
        {
            language = AdvisorLanguage.Russian;
            return true;
        }
        if (MatchesPrefix(normalized, "zh", "zhs", "zht", "zho", "chi"))
        {
            language = AdvisorLanguage.Chinese;
            return true;
        }
        if (MatchesPrefix(normalized, "en", "eng"))
        {
            language = AdvisorLanguage.English;
            return true;
        }
        language = default;
        return false;
    }

    private static bool MatchesPrefix(string value, string twoLetter, params string[] aliases)
    {
        if (string.Equals(value, twoLetter, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var alias in aliases)
            if (string.Equals(value, alias, StringComparison.OrdinalIgnoreCase)) return true;
        return value.StartsWith(twoLetter + "-", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith(twoLetter + "_", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryLoadPersisted(out AdvisorLanguageSetting setting)
    {
        setting = AdvisorLanguageSetting.Auto;
        try
        {
            if (!File.Exists(SettingsPath)) return false;
            return TryParseSettingsJson(File.ReadAllText(SettingsPath), out setting);
        }
        catch { return false; }
    }

    private static string? ReadGameLanguage()
    {
        if (BuildAdvisor.Integration.BuildAdvisorRegression.IsRunning) return null;
        return ReadGameLanguageCore();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string? ReadGameLanguageCore()
    {
        try
        {
            var language = MegaCrit.Sts2.Core.Localization.LocManager.Instance?.Language;
            if (!string.IsNullOrWhiteSpace(language)) return language;
        }
        catch { }
        try
        {
            var saved = MegaCrit.Sts2.Core.Saves.SaveManager.Instance?.SettingsSave?.Language;
            if (!string.IsNullOrWhiteSpace(saved)) return saved;
        }
        catch { }
        return null;
    }
}
