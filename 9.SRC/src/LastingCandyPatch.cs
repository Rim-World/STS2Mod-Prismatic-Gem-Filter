using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

namespace PrismaticGemFilter;

/// <summary>
///     对遗物「吃不完的糖」额外生成的能力牌补一次过滤。
///     <para>
///         该遗物先读 <see cref="CardCreationOptions.GetPossibleCards" />，再新建一个带
///         <c>NoModifyHooks | NoCardPoolModifications</c> 的嵌套选项，用已扩宽的 <c>CardPools</c>
///         另抽一张能力牌。主补丁按设计不处理这种嵌套入口，否则会波及色彩哲学家等不属于棱彩宝石的奖励。
///         因此这里只在这个遗物返回成功后，检查它刚追加到列表末尾的那一张牌。
///     </para>
///     <para>
///         判定复用主补丁的 <see cref="CardCreationPatch.ShouldFilter" /> 与
///         <see cref="CardCreationPatch.GetOwnPoolEntries" />；删除时把返回值改成 <c>false</c>，
///         表示这次修改没有留下额外奖励。规则见 SP-046。
///     </para>
/// </summary>
internal sealed class LastingCandyPatch : IPatchMethod
{
    public static string PatchId => "prismatic_gem_filter.lasting_candy_extra";

    public static string Description => "过滤吃不完的糖额外生成的能力牌";

    /// <summary>
    ///     这个入口是可选增强：找不到目标时不应停用主过滤补丁。
    ///     失败会在 RitsuLib 的补丁报告里以 Optional 记录。
    /// </summary>
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(
            typeof(LastingCandy),
            nameof(LastingCandy.TryModifyCardRewardOptions),
            [typeof(Player), typeof(List<CardCreationResult>), typeof(CardCreationOptions)]),
    ];

    /// <summary>
    ///     后置处理。只检查本次调用新增的最后一张牌，不扫描或改写原有奖励。
    ///     异常时保留原奖励，不把异常抛进奖励链路。
    /// </summary>
    /// <param name="player">本次奖励所属玩家。</param>
    /// <param name="rewardOptions">原奖励列表；成功时新增的牌位于末尾。</param>
    /// <param name="creationOptions">原奖励选项，用于复用主补丁的早退规则。</param>
    /// <param name="__result">原方法是否追加了一张牌。删除后改为 false。</param>
    public static void Postfix(
        Player player,
        List<CardCreationResult> rewardOptions,
        CardCreationOptions creationOptions,
        ref bool __result)
    {
        try
        {
            if (!__result || rewardOptions is null || rewardOptions.Count == 0)
                return;
            if (player?.Character is null || creationOptions is null)
                return;

            var settings = ModSettings.Current;
            if (!settings.MasterEnabled)
                return;

            if (!CardCreationPatch.ShouldFilter(creationOptions, player, settings.Mode))
                return;

            var exclusions = FilterIndex.Get();
            if (exclusions.Count == 0)
                return;

            var added = rewardOptions[rewardOptions.Count - 1];
            var card = added?.Card;
            if (card is null)
                return;

            var single = new List<CardModel>(1) { card };
            var kept = CardFilter.Apply(
                single,
                CardCreationPatch.GetOwnPoolEntries(player),
                exclusions,
                out var stats);

            if (stats.Removed == 0)
                return;

            rewardOptions.RemoveAt(rewardOptions.Count - 1);
            __result = false;

            Plugin.Logger.Info(
                $"[filter] source=lasting_candy candidates=1 removed={stats.Removed} " +
                $"kept=0 poolGate={stats.PoolGateSkipped} otherPool={stats.OtherPoolCards} " +
                $"entry={card.Id.Entry}");
        }
        catch (Exception ex)
        {
            Plugin.Logger.Error($"[filter] lasting candy extra failed, reward left unchanged: {ex}");
        }
    }
}
