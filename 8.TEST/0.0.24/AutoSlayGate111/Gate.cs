using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.AutoSlay.Handlers.Screens;
using MegaCrit.Sts2.Core.Events.Custom.CrystalSphereEvent;
using MegaCrit.Sts2.Core.Events.Custom.CrystalSphereEvent.CrystalSphereItems;
using MegaCrit.Sts2.Core.Nodes.Events.Custom.CrystalSphere;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Modifiers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace AutoSlayGate;

/// <summary>
///     0.111.1 验收测试门。只在测试期间放进游戏目录。
///     作用：翻转发行版判定、注入棱彩宝石、挂候选/奖励探针，并按 <c>GATE_CASE</c> 执行一条验收入口。
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class Gate
{
    public static void Initialize()
    {
        Log.Info("[gate] AutoSlayGate 载入（0.111 验收分支）");
        new Harmony("prismatic_gem_filter.autoslay_gate").PatchAll(typeof(Gate).Assembly);
        GemInjector.Start();
        Log.Info("[gate] 补丁完成：IsReleaseGame→false，候选与奖励探针已挂");
    }
}

/// <summary>把发行版判定改回 false。游戏据此才会解析 autoslay 参数。</summary>
[HarmonyPatch(typeof(NGame), nameof(NGame.IsReleaseGame))]
internal static class ReleaseFlagPatch
{
    [HarmonyPostfix]
    private static void Postfix(ref bool __result)
    {
        __result = false;
    }
}

/// <summary>对局内注入棱彩宝石，然后启动 GATE_CASE 指定的验收场景。</summary>
internal static class GemInjector
{
    private const string GemId = "PRISMATIC_GEM";
    private const int MaxPolls = 2400;

    public static void Start()
    {
        if (Environment.GetEnvironmentVariable("GATE_NO_GEM") == "1")
        {
            Log.Info("[gate] GATE_NO_GEM=1，跳过棱彩宝石注入");
            return;
        }

        TaskHelper.RunSafely(LoopAsync());
    }

    private static async Task LoopAsync()
    {
        for (var i = 0; i < MaxPolls; i++)
        {
            await Task.Delay(500);
            try
            {
                var manager = RunManager.Instance;
                if (manager is null || !manager.IsInProgress)
                    continue;

                var state = manager.DebugOnlyGetState();
                if (state is null)
                    continue;

                var me = LocalContext.GetMe(state);
                if (me is null)
                    continue;

                var gem = ModelDb.AllRelics.FirstOrDefault(relic => relic.Id.Entry == GemId);
                if (gem is null)
                {
                    Log.Error("[gate] 找不到 PRISMATIC_GEM 模型，注入中止");
                    return;
                }

                if (me.GetRelicById(gem.Id) is null)
                {
                    Log.Info("[gate] 对局已开始，开始注入棱彩宝石");
                    await RelicCmd.Obtain(gem.ToMutable(), me);
                    Log.Info("[gate] 棱彩宝石注入完成");
                }
                else
                {
                    Log.Info("[gate] 本地玩家已持有棱彩宝石，注入结束");
                }

                CaseRunner.Start();
                return;
            }
            catch (Exception ex)
            {
                Log.Error($"[gate] 注入异常：{ex.GetType().Name}: {ex.Message}");
                return;
            }
        }

        Log.Error("[gate] 注入超时：20 分钟内没有等到对局");
    }
}

/// <summary>按环境变量执行一条测试入口。没有 GATE_CASE 时不动作。</summary>
internal static class CaseRunner
{
    private static bool _started;
    private static readonly Queue<string> MapCommands = new();

    public static void Start()
    {
        if (_started)
            return;

        var name = Environment.GetEnvironmentVariable("GATE_CASE");
        if (string.IsNullOrWhiteSpace(name))
            return;

        _started = true;
        TaskHelper.RunSafely(RunAsync(name.Trim().ToLowerInvariant()));
    }

    public static bool TryTakeMapCommand(out string command)
    {
        lock (MapCommands)
        {
            if (MapCommands.Count > 0)
            {
                command = MapCommands.Dequeue();
                return true;
            }
        }

        command = string.Empty;
        return false;
    }

    private static void Enqueue(string command)
    {
        lock (MapCommands)
            MapCommands.Enqueue(command);
    }

    /// <summary>
    ///     从地图处理器的位置执行入口命令，避免 AutoSlayer 正在等待地图时直接跳转。
    ///     发牌类命令不等待奖励界面，交给 AutoSlayer 的 drain 循环领取。
    /// </summary>
    public static async Task ExecuteMapCommandAsync(string text)
    {
        Log.Info($"[case] map-command={text}");
        var console = new DevConsole(shouldAllowDebugCommands: true);
        var result = console.ProcessCommand(text);
        Log.Info($"[case] map-command={text} success={result.success} msg={result.msg}");
        if (!result.success)
            throw new InvalidOperationException($"map command failed: {text}: {result.msg}");
        if (result.task is null)
            return;

        if (text.StartsWith("relic ", StringComparison.Ordinal) ||
            text.Equals("gaterestheal", StringComparison.Ordinal))
        {
            TaskHelper.RunSafely(result.task);
            await Task.Delay(500);
            return;
        }

        await result.task;
        await Task.Delay(500);
    }

    private static async Task RunAsync(string name)
    {
        try
        {
            Log.Info($"[case] start name={name}");
            await Task.Delay(1500);
            switch (name)
            {
                case "orrery":
                    await CommandAsync("relic ORRERY");
                    await Task.Delay(12000);
                    break;
                case "lostcoffer":
                    await CommandAsync("relic LOST_COFFER");
                    await Task.Delay(8000);
                    break;
                case "glasseye":
                    await CommandAsync("relic GLASS_EYE");
                    await Task.Delay(15000);
                    break;
                case "prayer":
                    Enqueue("relic PRAYER_WHEEL");
                    Enqueue("fight CULTISTS_NORMAL");
                    await WaitCombatAsync("prayer");
                    break;
                case "white":
                    Enqueue("relic WHITE_STAR");
                    Enqueue("room ELITE");
                    await WaitCombatAsync("white");
                    break;
                case "dream":
                    Enqueue("relic DREAM_CATCHER");
                    Enqueue("room RestSite");
                    Enqueue("gaterestheal");
                    await Task.Delay(30000);
                    break;
                case "kaleido":
                    Enqueue("relic KALEIDOSCOPE");
                    await Task.Delay(20000);
                    break;
                case "seaglass":
                    Enqueue("relic SEA_GLASS");
                    await Task.Delay(25000);
                    break;
                case "colorful":
                    Enqueue("event COLORFUL_PHILOSOPHERS");
                    await Task.Delay(25000);
                    break;
                case "crystal":
                    Enqueue("event CRYSTAL_SPHERE");
                    await Task.Delay(35000);
                    break;
                case "trial":
                    Enqueue("event TRIAL");
                    await Task.Delay(35000);
                    break;
                case "shop":
                    Enqueue("room Shop");
                    await Task.Delay(20000);
                    break;
                case "event":
                    Enqueue("event INFESTED_AUTOMATON");
                    await Task.Delay(25000);
                    break;
                case "hunt":
                    await RunHuntAsync();
                    break;
                case "character":
                    RunCharacterProbe();
                    await Task.Delay(3000);
                    break;
                case "lasting":
                    await CommandAsync("relic LASTING_CANDY");
                    await CommandAsync("gatelasting");
                    await CommandAsync("gatelastingroll");
                    await Task.Delay(2000);
                    break;
                default:
                    Log.Warn($"[case] 未知场景：{name}");
                    break;
            }

            Log.Info("[case] finished");
        }
        catch (Exception ex)
        {
            Log.Error($"[case] failed name={name}: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            await Task.Delay(4000);
            try
            {
                Log.Info("[case] quitting");
                NGame.Instance?.GetTree()?.Quit(0);
            }
            catch (Exception ex)
            {
                Log.Error($"[case] quit failed: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    private static async Task CommandAsync(string text)
    {
        var console = new DevConsole(shouldAllowDebugCommands: true);
        var result = console.ProcessCommand(text);
        Log.Info($"[case] command={text} success={result.success} msg={result.msg}");
        if (!result.success)
            throw new InvalidOperationException($"command failed: {text}: {result.msg}");
        if (result.task is not null)
            await result.task;
        await Task.Delay(500);
    }

    /// <summary>用真实的 TheHunt 卡牌效果触发额外卡牌奖励。</summary>
    private static async Task RunHuntAsync()
    {
        Enqueue("fight CULTISTS_NORMAL");
        await WaitUntilAsync(() => CombatManager.Instance.IsInProgress, 30000, "hunt combat");
        var combat = CombatManager.Instance.DebugOnlyGetState();
        var me = LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState());
        var enemy = combat.HittableEnemies.FirstOrDefault();
        if (me is null || enemy is null)
            throw new InvalidOperationException("hunt: no player or target");
        await CreatureCmd.SetCurrentHp(enemy, 1);
        await CommandAsync("energy 9");
        await CommandAsync("card THE_HUNT");
        await Task.Delay(500);
        var card = PileType.Hand.GetPile(me).Cards
            .FirstOrDefault(model => model.Id.Entry == "THE_HUNT");
        Log.Info($"[case] hunt target={enemy.Monster.Id.Entry} hp={enemy.CurrentHp} inHand={card is not null}");
        if (card is not null)
        {
            await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, enemy);
        }
        else
        {
            Log.Info("[case] hunt card already played by AutoSlayer");
        }
        await WaitUntilAsync(() => !CombatManager.Instance.IsInProgress, 30000, "hunt combat end");
        await Task.Delay(10000);
    }

    private static async Task WaitCombatAsync(string label)
    {
        await WaitUntilAsync(() => CombatManager.Instance.IsInProgress, 30000, label + " combat start");
        await WaitUntilAsync(() => !CombatManager.Instance.IsInProgress, 90000, label + " combat end");
        await Task.Delay(10000);
    }

    private static async Task WaitUntilAsync(Func<bool> predicate, int milliseconds, string what)
    {
        var end = Environment.TickCount + milliseconds;
        while (Environment.TickCount < end)
        {
            if (predicate())
                return;
            await Task.Delay(250);
        }
        throw new TimeoutException($"wait timeout: {what}");
    }

    /// <summary>
    ///     A5-6 的修正器分支。直接套用 CharacterCards 的卡牌奖励修改，
    ///     只验证该分支的过滤行为；不把它说成完整自定义模式。
    /// </summary>
    private static void RunCharacterProbe()
    {
        var state = RunManager.Instance.DebugOnlyGetState();
        var me = LocalContext.GetMe(state);
        if (me is null)
            throw new InvalidOperationException("character: no player");

        var other = ModelDb.AllCharacters.First(character => character.Id != me.Character.Id);
        var modifier = (CharacterCards)ModelDb.Modifier<CharacterCards>().ToMutable();
        modifier.CharacterModel = other.Id;

        var options = new CardCreationOptions(
                new[] { me.Character.CardPool },
                CardCreationSource.Encounter,
                CardRarityOddsType.RegularEncounter)
            .WithFlags(CardCreationFlags.IsCardReward);
        var modified = modifier.ModifyCardRewardCreationOptions(me, options);
        var cards = modified.GetPossibleCards(me).ToList();
        var otherCount = cards.Count(card => card.Pool != me.Character.CardPool);
        Log.Info(
            $"[case] character modifier={modifier.Id.Entry} other={other.Id.Entry} " +
            $"flags={modified.Flags} count={cards.Count} otherCount={otherCount}");
    }
}

/// <summary>
///     水晶球验收时，优先点开三张卡牌奖励所在格。
///     AutoSlay 随机点击可能只翻到两张；这里只在 GATE_CASE=crystal 时启用。
/// </summary>
[HarmonyPatch(typeof(NCrystalSphereScreen), nameof(NCrystalSphereScreen._Ready))]
internal static class CrystalCardRevealPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCrystalSphereScreen __instance)
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("GATE_CASE"),
                "crystal",
                StringComparison.OrdinalIgnoreCase))
            return;

        TaskHelper.RunSafely(RevealAsync(__instance));
    }

    private static async Task RevealAsync(NCrystalSphereScreen screen)
    {
        await Task.Delay(500);
        try
        {
            var cells = screen.GetNode<Godot.Control>("%Cells").GetChildren()
                .OfType<NCrystalSphereCell>()
                .ToList();
            var entityField = typeof(NCrystalSphereScreen).GetField(
                "_entity",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var entity = (CrystalSphereMinigame?)entityField?.GetValue(screen);
            if (entity is null)
            {
                Log.Warn("[case] crystal minigame entity is null");
                return;
            }

            var cardItems = entity.Items
                .Where(item => item is CrystalSphereCardReward)
                .ToList();
            Log.Info($"[case] crystal cardItems={cardItems.Count}");
            foreach (var item in cardItems)
            {
                var cell = cells.FirstOrDefault(candidate =>
                    candidate.Entity.X == item.Position.X &&
                    candidate.Entity.Y == item.Position.Y);
                if (cell is null)
                {
                    Log.Warn($"[case] crystal cell not found at {item.Position}");
                    continue;
                }
                Log.Info($"[case] crystal click card reward at {item.Position}");
                cell.EmitSignal(NClickableControl.SignalName.Released, cell);
                await Task.Delay(800);
                if (!screen.IsInsideTree())
                    return;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"[case] crystal reveal failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}

/// <summary>
///     在地图处理器处执行排队命令。直接调用 event/room/fight 会清掉地图，
///     让 AutoSlayer 的地图等待失败；在这里替换一次地图处理可以避免该竞态。
/// </summary>
[HarmonyPatch(typeof(MapScreenHandler), nameof(MapScreenHandler.HandleAsync))]
internal static class MapCommandPatch
{
    [HarmonyPrefix]
    private static bool Prefix(ref Task __result)
    {
        if (!CaseRunner.TryTakeMapCommand(out var command))
            return true;

        __result = CaseRunner.ExecuteMapCommandAsync(command);
        return false;
    }
}

/// <summary>候选集合探针，打印过滤之后的集合。</summary>
[HarmonyPatch(typeof(CardCreationOptions), nameof(CardCreationOptions.GetPossibleCards), new[] { typeof(Player) })]
internal static class CandidateProbePatch
{
    [HarmonyPostfix]
    [HarmonyPriority(300)]
    private static void Postfix(IEnumerable<CardModel> __result)
    {
        try
        {
            if (__result is null)
            {
                Log.Info("[probe] result=null");
                return;
            }

            var ids = __result.Select(card => card.Id.Entry).ToList();
            Log.Info($"[probe] count={ids.Count} ids={string.Join(",", ids)}");
        }
        catch (Exception ex)
        {
            Log.Error($"[probe] failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}

/// <summary>发牌结果探针：打印一次奖励真正给出的牌。</summary>
[HarmonyPatch(typeof(CardFactory), nameof(CardFactory.CreateForReward),
    new[] { typeof(Player), typeof(int), typeof(CardCreationOptions) })]
internal static class RewardProbePatch
{
    [HarmonyPostfix]
    private static void Postfix(IEnumerable<CardCreationResult> __result)
    {
        try
        {
            var ids = __result?.Select(result => result.Card.Id.Entry).ToList() ?? new List<string>();
            Log.Info($"[reward] count={ids.Count} ids={string.Join(",", ids)}");
        }
        catch (Exception ex)
        {
            Log.Error($"[reward] failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}

/// <summary>
///     观察「吃不完的糖」的额外牌。优先级 300 晚于本模组默认的 400，
///     因此在修复版里看到的是补丁删除后的列表；在未修复的 0.0.23 里看到 4 张。
/// </summary>
[HarmonyPatch(typeof(LastingCandy), nameof(LastingCandy.TryModifyCardRewardOptions),
    new[] { typeof(Player), typeof(List<CardCreationResult>), typeof(CardCreationOptions) })]
internal static class LastingCandyProbePatch
{
    [HarmonyPostfix]
    [HarmonyPriority(300)]
    private static void Postfix(List<CardCreationResult> rewardOptions, bool __result)
    {
        try
        {
            var ids = rewardOptions.Select(result => result.Card.Id.Entry).ToList();
            Log.Info($"[lasting] result={__result} count={ids.Count} ids={string.Join(",", ids)}");
        }
        catch (Exception ex)
        {
            Log.Error($"[lasting] probe failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}

/// <summary>
///     直接调用本模组的额外牌后置补丁，用确定的卡牌验证池门控：
///     DEFRAGMENT 是故障机器人能力牌，属于已启用的集中组，应被删除；
///     BARRICADE 是铁甲战士能力牌，即使标识在排除集合里，也必须由池门控保留。
/// </summary>
public sealed class GateLastingCmd : AbstractConsoleCmd
{
    public override string CmdName => "gatelasting";
    public override string Args => "";
    public override string Description => "测试用：直接验证吃不完的糖额外牌补丁";
    public override bool IsNetworked => false;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (issuingPlayer is null)
            return new CmdResult(false, "没有正在进行的对局。");

        var patchType = Type.GetType("PrismaticGemFilter.LastingCandyPatch, PrismaticGemFilter");
        var postfix = patchType?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (postfix is null)
            return new CmdResult(false, "找不到 LastingCandyPatch.Postfix。");

        var options = new CardCreationOptions(
                ModelDb.AllCardPools,
                CardCreationSource.Encounter,
                CardRarityOddsType.RegularEncounter)
            .WithFlags(CardCreationFlags.IsCardReward | CardCreationFlags.IsFromCombat);

        foreach (var entry in new[] { "DEFRAGMENT", "BARRICADE" })
        {
            var card = ModelDb.AllCards.FirstOrDefault(c => c.Id.Entry == entry);
            if (card is null)
            {
                Log.Error($"[gate-last] missing card {entry}");
                continue;
            }

            var rewards = new List<CardCreationResult> { new(card) };
            var patchArgs = new object?[] { issuingPlayer, rewards, options, true };
            postfix.Invoke(null, patchArgs);
            Log.Info($"[gate-last] entry={entry} result={patchArgs[3]} count={rewards.Count} " +
                     $"ids={string.Join(",", rewards.Select(r => r.Card.Id.Entry))}");
        }

        return new CmdResult(true, "已执行额外牌补丁探针，详见日志 [gate-last]");
    }
}

/// <summary>
///     走真实的「吃不完的糖」生成路径：设置触发计数，构造完整奖励选项，
///     连续生成多次额外能力牌，记录每次补丁后的结果。
/// </summary>
public sealed class GateLastingRollCmd : AbstractConsoleCmd
{
    public override string CmdName => "gatelastingroll";
    public override string Args => "";
    public override string Description => "测试用：走真实吃不完的糖路径生成额外牌";
    public override bool IsNetworked => false;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (issuingPlayer is null)
            return new CmdResult(false, "没有正在进行的对局。");

        var candy = issuingPlayer.GetRelic<LastingCandy>();
        if (candy is null)
            return new CmdResult(false, "玩家没有吃不完的糖。");

        for (var i = 0; i < 20; i++)
        {
            candy.CombatRewardsSeen = 1;
            var rewards = new List<CardCreationResult>();
            var options = new CardCreationOptions(
                    ModelDb.AllCardPools,
                    CardCreationSource.Encounter,
                    CardRarityOddsType.RegularEncounter)
                .WithFlags(CardCreationFlags.IsCardReward | CardCreationFlags.IsFromCombat);
            var changed = candy.TryModifyCardRewardOptions(issuingPlayer, rewards, options);
            Log.Info($"[gate-last-roll] i={i} changed={changed} count={rewards.Count} " +
                     $"ids={string.Join(",", rewards.Select(r => r.Card.Id.Entry))}");
        }

        return new CmdResult(true, "已执行 20 次真实额外牌路径，详见 [gate-last-roll]");
    }
}

/// <summary>休息处回血命令，触发梦境捕手的奖励钩子。</summary>
public sealed class GateRestHealCmd : AbstractConsoleCmd
{
    public override string CmdName => "gaterestheal";
    public override string Args => "";
    public override string Description => "测试用：执行一次休息处回血";
    public override bool IsNetworked => false;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (issuingPlayer is null)
            return new CmdResult(false, "没有正在进行的对局。");

        TaskHelper.RunSafely(HealRestSiteOption.ExecuteRestSiteHeal(issuingPlayer, isMimicked: false));
        return new CmdResult(true, "已执行休息处回血（不等奖励界面）");
    }
}

/// <summary>设置状态探针，保留原有分层验证。</summary>
internal static class StateProbe
{
    private static bool _ran;

    public static void RunOnce()
    {
        if (_ran)
            return;
        _ran = true;

        try
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate => candidate.GetName().Name == "PrismaticGemFilter");
            if (assembly is null)
            {
                Log.Warn("[state] PrismaticGemFilter 程序集未加载，跳过");
                return;
            }

            var settingsType = assembly.GetType("PrismaticGemFilter.ModSettings", throwOnError: true)!;
            var groupsType = assembly.GetType("PrismaticGemFilter.CardGroups", throwOnError: true)!;
            var groupBindings = (IDictionary)settingsType
                .GetField("GroupBindings", BindingFlags.Static | BindingFlags.NonPublic)!
                .GetValue(null)!;
            var cardBindings = (IDictionary)settingsType
                .GetField("CardBindings", BindingFlags.Static | BindingFlags.NonPublic)!
                .GetValue(null)!;
            var filteredBinding = settingsType
                .GetProperty("FilteredBinding", BindingFlags.Static | BindingFlags.NonPublic)!
                .GetValue(null)!;

            var forge = FindGroup(groupsType, "forge");
            var star = FindGroup(groupsType, "star");
            var original = new List<string>((List<string>)Read(filteredBinding)!);

            Log.Info(
                $"[state] initial bigBangExempt={ReadBool(cardBindings, "BIG_BANG")} " +
                $"smithExempt={ReadBool(cardBindings, "THE_SMITH")} " +
                $"forge={ReadBool(groupBindings, "forge")} star={ReadBool(groupBindings, "star")} " +
                $"forgeCount={Count((List<string>)Read(filteredBinding)!, forge)}/{Members(forge).Length} " +
                $"starCount={Count((List<string>)Read(filteredBinding)!, star)}/{Members(star).Length}");

            Write(cardBindings["BIG_BANG"]!, false);
            Write(groupBindings["forge"]!, false);
            Log.Info(
                $"[state] bigBangFiltered forge={ReadBool(groupBindings, "forge")} " +
                $"forgeCount={Count((List<string>)Read(filteredBinding)!, forge)}/{Members(forge).Length}");

            Write(groupBindings["forge"]!, true);
            Write(filteredBinding, new List<string>(original));
            Save(filteredBinding);
            Log.Info($"[state] restored count={original.Count}");
        }
        catch (Exception ex)
        {
            Log.Error($"[state] probe failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static object FindGroup(Type groupsType, string id)
    {
        var all = (Array)groupsType.GetField("All", BindingFlags.Static | BindingFlags.Public)!.GetValue(null)!;
        return all.Cast<object>().First(group =>
            (string)group.GetType().GetProperty("Id")!.GetValue(group)! == id);
    }

    private static string[] Members(object group) =>
        (string[])group.GetType().GetProperty("Members")!.GetValue(group)!;

    private static int Count(List<string> filtered, object group) =>
        Members(group).Count(entry => filtered.Contains(entry, StringComparer.Ordinal));

    private static object? Read(object binding) =>
        binding.GetType().GetMethod("Read", Type.EmptyTypes)!.Invoke(binding, null);

    private static bool ReadBool(IDictionary bindings, string key) =>
        (bool)Read(bindings[key]!)!;

    private static void Write(object binding, object value) =>
        binding.GetType().GetMethods()
            .First(method => method.Name == "Write" && method.GetParameters().Length == 1)
            .Invoke(binding, [value]);

    private static void Save(object binding) =>
        binding.GetType().GetMethod("Save", Type.EmptyTypes)!.Invoke(binding, null);
}
