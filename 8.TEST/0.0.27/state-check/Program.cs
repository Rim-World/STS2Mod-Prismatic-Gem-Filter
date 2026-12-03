using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

var assembly = Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, "PrismaticGemFilter.dll"));

var groupsType = assembly.GetType("PrismaticGemFilter.CardGroups", throwOnError: true)!;
var exclusionType = assembly.GetType("PrismaticGemFilter.ExclusionTable", throwOnError: true)!;
var stateType = assembly.GetType("PrismaticGemFilter.FilterState", throwOnError: true)!;
var groupType = assembly.GetType("PrismaticGemFilter.CardGroup", throwOnError: true)!;

var build = groupsType.GetMethod("Build", BindingFlags.Static | BindingFlags.NonPublic)!;
var defaultGroupsMethod = stateType.GetMethod("DefaultGroups", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var buildPoolMethod = stateType.GetMethod("BuildPool", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var isGroupEnabledMethod = stateType.GetMethod("IsGroupEnabled", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var setExemptMethod = stateType.GetMethod("SetExempt", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var setGroupMethod = stateType.GetMethod("SetGroupEnabled", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var countInPoolMethod = stateType.GetMethod("CountInPool", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;

var explicitKeys = ((IEnumerable)exclusionType
    .GetProperty("ExplicitExemptionKeys", BindingFlags.Static | BindingFlags.Public)!
    .GetValue(null)!).Cast<string>().ToArray();
var defaultKeys = ((IEnumerable)exclusionType
    .GetField("DefaultExcludedKeys", BindingFlags.Static | BindingFlags.Public)!
    .GetValue(null)!).Cast<string>().ToHashSet(StringComparer.Ordinal);

var defaultGroups = (Dictionary<string, bool>)defaultGroupsMethod.Invoke(null, null)!;
object[] BuildGroups(bool hasFool) =>
    ((Array)build.Invoke(null, [hasFool])!).Cast<object>().ToArray();
string Id(object group) => (string)group.GetType().GetProperty("Id")!.GetValue(group)!;
string[] Members(object group) => (string[])group.GetType().GetProperty("Members")!.GetValue(group)!;
HashSet<string> BuildPool(IEnumerable groups, HashSet<string> enabled, HashSet<string> exemptions)
{
    var source = groups.Cast<object>().ToArray();
    var array = Array.CreateInstance(groupType, source.Length);
    for (var i = 0; i < source.Length; i++)
        array.SetValue(source[i], i);
    return (HashSet<string>)buildPoolMethod.Invoke(null, [array, enabled, exemptions])!;
}

var groups114 = BuildGroups(true);
var groups111 = BuildGroups(false);
var visible114 = groups114.Where(group => Members(group).Length > 0).ToArray();
var visible111 = groups111.Where(group => Members(group).Length > 0).ToArray();
var defaultEnabled = defaultGroups.Where(pair => pair.Value).Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal);
var pool114 = BuildPool(visible114, defaultEnabled, explicitKeys.ToHashSet(StringComparer.Ordinal));
var pool111 = BuildPool(visible111, defaultEnabled, explicitKeys.ToHashSet(StringComparer.Ordinal));
var expectedCounts = new Dictionary<string, int>
{
    ["ironclad"] = 12, ["osty"] = 11, ["summon"] = 8, ["doom"] = 14,
    ["soul"] = 9, ["ethereal"] = 6, ["orb"] = 25, ["focus"] = 5,
    ["sly"] = 9, ["shiv"] = 12, ["poison"] = 12, ["forge"] = 13,
    ["star"] = 30, ["arrow"] = 23, ["impale"] = 10, ["multiplayer"] = 12,
    ["bugged"] = 1, ["sadness"] = 13,
};

var failures = 0;
void Check(string name, bool condition)
{
    Console.WriteLine((condition ? "PASS " : "FAIL ") + name);
    if (!condition)
        failures++;
}
bool HasFoolEntry(IEnumerable<string> entries) =>
    entries.Any(entry => entry is "COVERING_FIRE" or "BLOT_OUT_THE_SKY" or "BRIGHTEN_UP" or "VITRIOL" or "ARCHERY" or "WHISTLING_ARROWS");

Check("group count 18", groups114.Length == 18 && groups111.Length == 18);
Check("default groups 18", defaultGroups.Count == 18);
Check("default enabled 16", defaultEnabled.Count == 16);
Check("visible 114 18", visible114.Length == 18);
Check("visible 111 14", visible111.Length == 14);
Check("visible entries 114 225", visible114.Sum(group => Members(group).Length) == 225);
Check("visible entries 111 177", visible111.Sum(group => Members(group).Length) == 177);
Check("default excluded 182", defaultKeys.Count == 182);
Check("default pool 114 == default excluded", pool114.SetEquals(defaultKeys));
Check("default pool 111 137", pool111.Count == 137);
Check("pool 111 has no hidden Fool entry", !HasFoolEntry(pool111));
Check("explicit exemptions 16", explicitKeys.Length == 16);
Check("explicit exemptions unique", explicitKeys.Distinct(StringComparer.Ordinal).Count() == 16);
Check("explicit exemptions sorted", explicitKeys.SequenceEqual(explicitKeys.Order(StringComparer.Ordinal)));
Check("visible 111 exemptions 14", explicitKeys.Count(entry => visible111.Any(group => Members(group).Contains(entry, StringComparer.Ordinal))) == 14);
Check("multiplayer 114 12 / 111 11", Members(visible114.Single(group => Id(group) == "multiplayer")).Length == 12
    && Members(visible111.Single(group => Id(group) == "multiplayer")).Length == 11);
Check("no hidden group visible on 111", visible111.All(group => Id(group) is not ("arrow" or "impale" or "bugged" or "sadness")));
Check("group member counts", expectedCounts.All(pair => Members(groups114.Single(group => Id(group) == pair.Key)).Length == pair.Value));

var arrow = groups114.Single(group => Id(group) == "arrow");
Check("arrow has 23 members", Members(arrow).Length == 23);
Check("arrow has Archery", Members(arrow).Contains("ARCHERY", StringComparer.Ordinal));
Check("arrow has Brace", Members(arrow).Contains("BRACE", StringComparer.Ordinal));
Check("arrow has Dislike You", Members(arrow).Contains("DISLIKE_YOU", StringComparer.Ordinal));
Check("arrow has Honing", Members(arrow).Contains("HONING", StringComparer.Ordinal));
Check("arrow has Nock", Members(arrow).Contains("NOCK", StringComparer.Ordinal));
Check("arrow has Quietus", Members(arrow).Contains("QUIETUS", StringComparer.Ordinal));
Check("arrow has Quiver", Members(arrow).Contains("QUIVER", StringComparer.Ordinal));
Check("arrow has Show Off", Members(arrow).Contains("SHOW_OFF", StringComparer.Ordinal));
Check("arrow has Whistling Arrows", Members(arrow).Contains("WHISTLING_ARROWS", StringComparer.Ordinal));
Check("arrow has Yah", Members(arrow).Contains("YAH", StringComparer.Ordinal));
Check("arrow members not default exempt", new[] { "ARCHERY", "BRACE", "DISLIKE_YOU", "HONING", "NOCK", "QUIETUS", "QUIVER", "SHOW_OFF", "WHISTLING_ARROWS", "YAH" }.All(entry => !explicitKeys.Contains(entry)));
Check("default pool has Archery", pool114.Contains("ARCHERY"));
Check("default pool has Whistling Arrows", pool114.Contains("WHISTLING_ARROWS"));
var summon = groups114.Single(group => Id(group) == "summon");
var forge = groups114.Single(group => Id(group) == "forge");
var star = groups114.Single(group => Id(group) == "star");
Check("star has 30 members", Members(star).Length == 30);
Check("star has Genesis", Members(star).Contains("GENESIS", StringComparer.Ordinal));
Check("star has Stardust", Members(star).Contains("STARDUST", StringComparer.Ordinal));
Check("forge has Parry", Members(forge).Contains("PARRY", StringComparer.Ordinal));
Check("forge has Sword Sage", Members(forge).Contains("SWORD_SAGE", StringComparer.Ordinal));
Check("forge has 13 members", Members(forge).Length == 13);
Check("Parry not default exempt", !explicitKeys.Contains("PARRY", StringComparer.Ordinal));
Check("Sword Sage not default exempt", !explicitKeys.Contains("SWORD_SAGE", StringComparer.Ordinal));
Check("default pool has Parry", pool114.Contains("PARRY") && pool111.Contains("PARRY"));
Check("default pool has Sword Sage", pool114.Contains("SWORD_SAGE") && pool111.Contains("SWORD_SAGE"));
Check("Genesis not default exempt", !explicitKeys.Contains("GENESIS", StringComparer.Ordinal));
Check("Stardust not default exempt", !explicitKeys.Contains("STARDUST", StringComparer.Ordinal));
Check("default pool has Genesis", pool114.Contains("GENESIS") && pool111.Contains("GENESIS"));
Check("default pool has Stardust", pool114.Contains("STARDUST") && pool111.Contains("STARDUST"));
var noExemptions = new HashSet<string>(StringComparer.Ordinal);
var oneExemption = new HashSet<string>(["CLEANSE"], StringComparer.Ordinal);
var summonPool = BuildPool(new[] { summon }, new HashSet<string>(["summon"], StringComparer.Ordinal), noExemptions);
var summonPoolOne = BuildPool(new[] { summon }, new HashSet<string>(["summon"], StringComparer.Ordinal), oneExemption);
Check("pool group off empty", BuildPool(new[] { summon }, new HashSet<string>(), noExemptions).Count == 0);
Check("pool group on 8", summonPool.Count == 8);
Check("pool group on exemption 7", summonPoolOne.Count == 7);
Check("pool cross-group BIG_BANG", BuildPool(new[] { forge }, new HashSet<string>(["forge"], StringComparer.Ordinal), noExemptions).Contains("BIG_BANG")
    && BuildPool(new[] { star }, new HashSet<string>(["star"], StringComparer.Ordinal), noExemptions).Contains("BIG_BANG"));
Check("pool cross-group exemption", !BuildPool(new[] { forge, star }, new HashSet<string>(["forge", "star"], StringComparer.Ordinal), new HashSet<string>(["BIG_BANG"], StringComparer.Ordinal)).Contains("BIG_BANG"));

var sourceExemptions = new[] { "B", "A" };
var added = (List<string>)setExemptMethod.Invoke(null, [sourceExemptions, "C", true])!;
var removed = (List<string>)setExemptMethod.Invoke(null, [added, "B", false])!;
Check("set exemption sorted add", added.SequenceEqual(new[] { "A", "B", "C" }, StringComparer.Ordinal));
Check("set exemption remove", removed.SequenceEqual(new[] { "A", "C" }, StringComparer.Ordinal));
Check("set exemption input untouched", sourceExemptions.SequenceEqual(new[] { "B", "A" }));
var groupSource = new Dictionary<string, bool> { ["ironclad"] = false };
var changedGroups = (Dictionary<string, bool>)setGroupMethod.Invoke(null, [groupSource, groups114.Single(group => Id(group) == "osty"), true])!;
Check("set group preserves source", changedGroups["ironclad"] == false && changedGroups["osty"] == true);
Check("set group fills defaults", changedGroups["summon"] == true && changedGroups["shiv"] == false);
Check("missing group key uses default", (bool)isGroupEnabledMethod.Invoke(null, [new Dictionary<string, bool>(), summon])!);
Check("count in pool", (int)countInPoolMethod.Invoke(null, [Members(summon), summonPool])! == 8);

var filterType = assembly.GetType("PrismaticGemFilter.CardFilter", throwOnError: true)!;
var applyMethod = filterType.GetMethod("Apply", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var idField = typeof(AbstractModel).GetField("<Id>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
CardModel MakeCard(string entry)
{
    var card = (CardModel)RuntimeHelpers.GetUninitializedObject(typeof(Anger));
    idField.SetValue(card, new ModelId("cards", entry));
    return card;
}
var cardA = MakeCard("A");
var cardB = MakeCard("B");
var cardC = MakeCard("C");
var candidates = new List<CardModel> { cardA, cardB, cardC };
var ownPool = new HashSet<string>(["A"], StringComparer.Ordinal);
var exclusionsForFilter = new HashSet<string>(["A", "C"], StringComparer.Ordinal);
var filterArgs = new object[] { candidates, ownPool, exclusionsForFilter, null! };
var kept = (List<CardModel>)applyMethod.Invoke(null, filterArgs)!;
var stats = filterArgs[3]!;
int Stat(string name) => (int)stats.GetType().GetProperty(name)!.GetValue(stats)!;
Check("CardFilter keeps own-pool excluded card", kept.Contains(cardA));
Check("CardFilter keeps non-excluded card", kept.Contains(cardB));
Check("CardFilter removes other-pool excluded card", !kept.Contains(cardC));
Check("CardFilter stats candidates", Stat("Candidates") == 3);
Check("CardFilter stats removed", Stat("Removed") == 1);
Check("CardFilter stats kept", Stat("Kept") == 2);
Check("CardFilter stats pool gate", Stat("PoolGateSkipped") == 1);
Check("CardFilter stats other pool", Stat("OtherPoolCards") == 2);

var lastingPatchType = assembly.GetType("PrismaticGemFilter.LastingCandyPatch", throwOnError: true)!;
var lastingTargets = (Array)lastingPatchType
    .GetMethod("GetTargets", BindingFlags.Static | BindingFlags.Public)!
    .Invoke(null, null)!;
Check("LastingCandy patch has one target", lastingTargets.Length == 1);
var lastingTarget = lastingTargets.GetValue(0)!;
var lastingTargetType = (Type)lastingTarget.GetType().GetProperty("TargetType")!.GetValue(lastingTarget)!;
var lastingMethodName = (string)lastingTarget.GetType().GetProperty("MethodName")!.GetValue(lastingTarget)!;
var lastingParameterTypes = (Type[]?)lastingTarget.GetType().GetProperty("ParameterTypes")!.GetValue(lastingTarget);
Check(
    "LastingCandy patch target signature",
    lastingTargetType.FullName == "MegaCrit.Sts2.Core.Models.Relics.LastingCandy"
    && lastingMethodName == "TryModifyCardRewardOptions"
    && lastingParameterTypes is { Length: 3 });
Check(
    "LastingCandy patch optional",
    (bool)lastingPatchType.GetProperty("IsCritical", BindingFlags.Static | BindingFlags.Public)!.GetValue(null)! == false);

Environment.ExitCode = failures == 0 ? 0 : 1;
Console.WriteLine($"failures={failures}");
