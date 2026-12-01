using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace AutoSlayGate;

/// <summary>
///     测试门。入口只做两件事：装 Harmony 补丁，写一行日志。
///     依据：父级 AGENTS.md「测试」一节，发行版必须让 <c>NGame.IsReleaseGame</c> 返回 false 才会处理
///     scenario 与 autoslay 启动参数。
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class Gate
{
    public static void Initialize()
    {
        Log.Info("[gate] AutoSlayGate 载入，准备翻转 IsReleaseGame");
        new Harmony("prismatic_gem_filter.autoslay_gate").PatchAll(typeof(Gate).Assembly);
        Log.Info("[gate] 补丁完成：IsReleaseGame→false，候选集合与发牌结果探针已挂");
    }
}

/// <summary>把发行版判定改回 false。游戏据此才会解析 scenario 参数。</summary>
[HarmonyPatch(typeof(NGame), nameof(NGame.IsReleaseGame))]
internal static class ReleaseFlagPatch
{
    [HarmonyPostfix]
    private static void Postfix(ref bool __result)
    {
        __result = false;
    }
}

/// <summary>
///     候选集合探针，打印过滤之后的集合。
///     <para>
///         优先级必须低于本模组过滤补丁的默认值，后置补丁才会更晚执行。
///         实测 600 比默认 400 更早执行，因此这里取 300。
///     </para>
/// </summary>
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

/// <summary>发牌结果探针：打印一次战斗奖励真正给出的三张牌。</summary>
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

/// <summary>
///     测试专用控制台命令：执行一次休息处回血。走的是游戏自己的
///     <c>HealRestSiteOption.ExecuteRestSiteHeal</c>，因此会触发休息处奖励钩子（梦境捕手）。
/// </summary>
public sealed class GateRestHealCmd : AbstractConsoleCmd
{
    public override string CmdName => "gaterestheal";

    public override string Args => "";

    public override string Description => "测试用：执行一次休息处回血，触发休息处奖励";

    public override bool IsNetworked => false;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        if (issuingPlayer is null)
        {
            return new CmdResult(false, "没有正在进行的对局。");
        }

        // 不把 Task 交给场景等待：OfferCustom 会停在奖励界面等人操作，等下去只会超时。
        TaskHelper.RunSafely(HealRestSiteOption.ExecuteRestSiteHeal(issuingPlayer, isMimicked: false));
        return new CmdResult(true, "已执行休息处回血（不等奖励界面）");
    }
}
