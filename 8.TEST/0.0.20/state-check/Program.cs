using System.Collections;
using System.Reflection;

var assembly = Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, "PrismaticGemFilter.dll"));

var groupsType = assembly.GetType("PrismaticGemFilter.CardGroups", throwOnError: true)!;
var exclusionType = assembly.GetType("PrismaticGemFilter.ExclusionTable", throwOnError: true)!;
var stateType = assembly.GetType("PrismaticGemFilter.FilterState", throwOnError: true)!;
var groupType = assembly.GetType("PrismaticGemFilter.CardGroup", throwOnError: true)!;

var build = groupsType.GetMethod("Build", BindingFlags.Static | BindingFlags.NonPublic)!;
var defaultGroupsMethod = stateType.GetMethod("DefaultGroups", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var buildPoolMethod = stateType.GetMethod("BuildPool", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
var isGroupEnabledMethod = stateType.GetMethod("IsGroupEnabled", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;

var defaultKeys = ((IEnumerable<string>)exclusionType
    .GetField("DefaultExcludedKeys", BindingFlags.Static | BindingFlags.Public)!
    .GetValue(null)!).ToHashSet(StringComparer.Ordinal);
var explicitKeys = ((IEnumerable<string>)exclusionType
    .GetProperty("ExplicitExemptionKeys", BindingFlags.Static | BindingFlags.Public)!
    .GetValue(null)!).ToHashSet(StringComparer.Ordinal);

var defaultGroups = (Dictionary<string, bool>)defaultGroupsMethod.Invoke(null, null)!;
object[] BuildGroups(bool hasFool) =>
    ((Array)build.Invoke(null, [hasFool])!).Cast<object>().ToArray();
string Id(object group) => (string)group.GetType().GetProperty("Id")!.GetValue(group)!;
string Section(object group) => (string)group.GetType().GetProperty("Section")!.GetValue(group)!;
bool DefaultEnabled(object group) => (bool)group.GetType().GetProperty("DefaultEnabled")!.GetValue(group)!;
string Kind(object group) => group.GetType().GetProperty("Kind")!.GetValue(group)!.ToString()!;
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
var ethereal = groups114.Single(group => Id(group) == "ethereal");
var star = groups114.Single(group => Id(group) == "star");
var defaultEnabled = defaultGroups.Where(pair => pair.Value).Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal);
var pool114 = BuildPool(visible114, defaultEnabled, explicitKeys);
var pool111 = BuildPool(visible111, defaultEnabled, explicitKeys);
var expectedMembers = new[]
{
    "VEILPIERCER", "PULL_FROM_BELOW", "PAGESTORM",
    "SPIRIT_OF_ASH", "BANSHEES_CRY", "EIDOLON",
};

var failures = 0;
void Check(string name, bool condition)
{
    Console.WriteLine((condition ? "PASS " : "FAIL ") + name);
    if (!condition)
        failures++;
}

Check("group count 18", groups114.Length == 18);
Check("default groups 18", defaultGroups.Count == 18);
Check("default enabled 15", defaultEnabled.Count == 15);
Check("default 114 visible 18", visible114.Length == 18);
Check("default 111 visible 14", visible111.Length == 14);
Check("ethereal section necrobinder", Section(ethereal) == "necrobinder");
Check("ethereal explicit", Kind(ethereal) == "Explicit");
Check("ethereal default enabled", DefaultEnabled(ethereal) && defaultGroups["ethereal"]);
Check("ethereal member order", Members(ethereal).SequenceEqual(expectedMembers, StringComparer.Ordinal));
Check("ethereal visible 0.111", Members(visible111.Single(group => Id(group) == "ethereal")).Length == 6);
Check("ethereal all default excluded", expectedMembers.All(defaultKeys.Contains));
Check("star member count 28", Members(star).Length == 28);
Check("star has Child of the Stars", Members(star).Contains("CHILD_OF_THE_STARS", StringComparer.Ordinal));
Check("Child of the Stars not default exempt", !explicitKeys.Contains("CHILD_OF_THE_STARS"));
Check("default pool 158", defaultKeys.Count == 158);
Check("pool 114 has six", expectedMembers.All(pool114.Contains));
Check("pool 111 has six", expectedMembers.All(pool111.Contains));
Check("pool 114 has Child of the Stars", pool114.Contains("CHILD_OF_THE_STARS"));
Check("pool 111 has Child of the Stars", pool111.Contains("CHILD_OF_THE_STARS"));
Check("missing group key defaults true", (bool)isGroupEnabledMethod.Invoke(null, [new Dictionary<string, bool>(), ethereal])!);

Environment.ExitCode = failures == 0 ? 0 : 1;
Console.WriteLine($"failures={failures}");
