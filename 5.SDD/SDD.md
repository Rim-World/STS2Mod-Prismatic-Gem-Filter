# 软件设计文档

## 状态

- 项目版本：0.0.26
- 代码状态：`9.SRC` 已实现 18 个分组开关（0.111 上可见 14 个）、总开关、独立的分组开关与全局豁免名单、按两者重算的实际过滤池、设置页、界面本地化、配置重置、按游戏版本能力显隐，以及「吃不完的糖」额外能力牌的专项过滤。
- 说明：SDD 的每条设计描述都对应一个源码符号。未实现的组件只登记职责，标注「未建立」。

## 上下文与范围

本项目是 Slay the Spire 2 的模组，进程内注入，通过 Harmony 后置修改发牌候选集合。它不新增加载器，不修改游戏文件。

系统边界：

- 边界内：过滤规则、开关模型、豁免清单、设置页、界面本地化、跨版本探测。
- 边界外：游戏自身的发牌流程、卡池定义、遗物实现、卡牌本地化文本。

## 组件分解

| 组件 | 源码符号 | 负责 | 不负责 |
|---|---|---|---|
| 入口 | `src/Plugin.cs` 的 `Plugin.Initialize` | 建日志、注册程序集、注册设置、注册补丁；补丁应用失败时停用本模组 | 不实现过滤判定，不读写存档 |
| 拦截层 | `src/CardCreationPatch.cs` 的 `CardCreationPatch.Postfix` | 在 `GetPossibleCards` 之后介入，按总开关与判定模式决定是否继续，取候选、调判定、写回结果、打日志、异常兜底 | 不解释开关含义，不做逐张判定，不建索引 |
| 额外牌拦截 | `src/LastingCandyPatch.cs` 的 `LastingCandyPatch.Postfix` | 在遗物「吃不完的糖」的 `TryModifyCardRewardOptions` 之后，只检查它刚追加的最后一张能力牌，复用主拦截层的早退规则、池门控与过滤池；删除时把返回值改为 `false` | 不扫描原有奖励，不放宽 `NoCardPoolModifications`，不改变其他遗物入口 |
| 判定规则 | `src/CardFilter.cs` 的 `CardFilter.Apply` | 逐张判定保留或排除，输出统计 | 不接触游戏对象以外的状态，不读玩家遗物，不读设置，不消耗随机数 |
| 分组定义 | `src/CardGroups.cs` 的 `CardGroups.All` 与 `CardGroups.Visible`，数据来自 `src/CardGroupTable.cs` | 登记 18 个分组的标识、所属分节、判定方式、默认勾选状态、是否多人专属与成员；按当前游戏版本剔除愚者卡池成员，另维护可见分组与界面分节顺序 `Sections` | 不保存勾选状态，不建索引，不探测版本 |
| 固定表 | `src/ExclusionTable.cs` | 提供 16 张显式默认豁免与默认组开关下的初始过滤池；初始池按默认开启分组的成员并集减去显式默认豁免，按全表行计算，含当前版本隐藏的愚者卡 | 不判断卡池归属，不读用户设置，不参与运行期判定 |
| 状态代数 | `src/FilterState.cs` | 分组开关读写、全局豁免读写、实际过滤池构建与张数统计；分组与豁免互不写入 | 不读写存档，不接触 `CardModel` |
| 过滤池 | `src/FilterIndex.cs` 的 `FilterIndex.Get` | 遍历当前版本可见且已开启的分组，把未豁免成员加入池；设置变过则重建 | 不逐张判定，不接触 `CardModel` |
| 设置模型 | `src/ModSettings.cs` 的 `SettingsModel`、`SettingsSnapshot` | 落盘两份独立状态、两个父绑定、快照与写入版本号；启动时按架构版本决定是否重置为默认值 | 不建索引，不做逐张判定 |
| 设置页 | `src/ModSettings.cs` 的 `ConfigurePage`、`AddGroupSection`、`ConfigureExemptionPage` | 渲染总开关、判定模式、当前版本可见的分组开关与豁免子页，按 `Sections` 分节，拼装本组贡献与跨组提示，把分组与单卡改动写入各自父绑定 | 不执行过滤；读取实际池时可能触发索引惰性重建 |
| 本地化 | `src/Localization.cs` | 按游戏语言取界面文案，卡名转查游戏的 `cards` 表 | 不含业务规则，不决定默认值 |
| 游戏能力探测 | `src/GameFeatures.cs` 的 `GameFeatures.HasFool` | 判断当前游戏有没有愚者内容，给分组定义提供唯一的能力输入 | 不做界面显隐，不改名单，不读设置 |

## 依赖与分层

允许的依赖方向：入口 → {拦截层, 额外牌拦截, 设置模型, 分组定义, 过滤池}；拦截层 → {判定规则, 过滤池, 设置模型, 分组定义}；额外牌拦截 → {拦截层的共享早退与卡池缓存, 判定规则, 过滤池, 设置模型}；过滤池 → {设置模型, 分组定义, 状态代数}；设置模型 → 固定表（默认豁免与默认池）；设置页 → {设置模型, 状态代数, 分组定义, 过滤池, 本地化}；分组定义 → 游戏能力探测。

禁止：判定规则 → 任何单例；游戏能力探测 → 设置模型、分组定义或任何界面组件；本地化 → 设置模型。

检查方式：`CardFilter.Apply` 的入参只有候选、卡池成员集合与一个排除集合，签名里没有 `Player`、`ModelDb`、`Plugin`、`ModSettings`；`CardGroups` 与 `ExclusionTable` 的成员都是 `static readonly` 常量表。

## 数据设计

### 落盘模型

`SettingsModel` 五个成员：

| 成员 | 类型 | 说明 |
|---|---|---|
| `SchemaVersion` | `int` | 架构版本，缺省 0（旧档没有这个字段时读作 0） |
| `Mode` | `FilterMode` | 判定模式，按数字存 |
| `MasterEnabled` | `bool` | 总开关，缺省 `true` |
| `Groups` | `Dictionary<string,bool>?` | 每组开关；缺键取分组默认值 |
| `Exemptions` | `List<string>?` | 全局豁免名单；缺省取 16 张默认豁免 |

`null` 表示玩家从未改过。默认 `Groups` 为 18 个分组按 `DefaultEnabled` 填满；默认 `Exemptions` 为 SP-021 的 16 张牌。默认实际池为默认开启分组成员并集减默认豁免，共 182 张。默认池按 `CardGroupTable.Rows` 全表与 `CardGroups.All` 的默认值计算，含当前版本隐藏的愚者卡；0.111 可见部分为 137 张。

分组开关独立落盘。它只决定该组是否向实际池贡献牌，不修改 `Exemptions`。单卡开关只读写 `Exemptions`，不修改 `Groups`。实际池由 `FilterState.BuildPool` 从两者重算，不落盘。规则见 SP-031 至 SP-039，取舍见 [ADR-016](../4.ADR/016-分组开关与卡牌豁免分层.md)。

0.0.8 递增到 2。默认豁免清单也变了，豁免清单按全量快照落盘，老档里没有新条目时不会自动补默认值，只能整份重置。实测日志 `8.TEST/0.0.8/自检-0.0.8重置与名单-godot.log` 第 444 行：`[settings] reset. schema 1 -> 2, groups=11/15 exemptions=8`。

0.0.11 递增到 3。默认豁免新增血肉戏法、洁净、唤起，暴涨的键由 `orb:BULK_UP` 改为 `focus:BULK_UP`。老档里的旧键已无效，新键又不在清单里，必须重置。0.113.1 无头日志：`[compat] fool=True source=type`、`groups=11/15 exemptions=11 pages=16`、`ready. groups=15 entries=180 exemptions=11 schema=3`。

0.0.12 递增到 4。豁免键由「分组标识:卡牌标识」改为裸卡牌标识，旧键全部失效；暴涨也移回球牌组。0.111.1 无头日志：`[compat] fool=False source=type`、`groups=8/11 exemptions=10 pages=12`、`ready. groups=11 entries=143 exemptions=10 schema=4`。对局内 `[filter] candidates=429 removed=99 kept=330 groups=8`。

0.0.13 递增到 5。`Groups` 与 `Exemptions` 合并为 `Filtered`，分组开关不再落盘。0.111.1 无头日志：`[compat] fool=False source=type`、`[settings] reset. schema 4 -> 5, filtered=121 explicitExemptions=10`、`registered ... groups=11 entries=143 filtered=99 stored=121 pages=12`、`ready ... filtered=121 schema=5`。对局内 `[index] groups=8 filtered=99`，3 条 `[filter] removed=99`。0.113.1 无头日志：`[compat] fool=True source=type`、`groups=15 entries=180 filtered=121 stored=121 pages=16`、`ready ... filtered=121 schema=5`。对局内 `[index] groups=11 filtered=121`，缺陷机器人默认 3 条 `[filter] removed=94 poolGate=27`；分组关闭后 `groups=10 filtered=111`、`removed=84`。

0.0.14 递增到 6。恢复独立 `Groups` 与 `Exemptions`，实际池由两者重算。0.113.1 无头日志：`[settings] reset. schema 5 -> 6, groups=11/15 exemptions=10 filtered=121`、`registered ... groups=11/15 entries=180 filtered=121 exemptions=10 schema=6 pages=16`、`[index] groups=11 filtered=121`。默认场景 3 条 `[filter] removed=121`；forge 关闭且 `BIG_BANG` 取消豁免、`THE_SMITH` 豁免时，`groups=10 filtered=112`，3 条 `removed=112`。

0.0.17 递增到 8，0.0.23 递增到 9。两次都是默认分组或默认豁免变化，旧档里的全量快照不会自动补新默认值，只能整份重置；0.0.23 把 `poison` 改为默认勾选，并在 `Exemptions` 中增加 `CORROSIVE_WAVE` 与 `BOUNCING_FLASK`。

### 分组与分节

`CardGroup` 是位置记录，六个字段：`Id`、`Section`、`Kind`、`DefaultEnabled`、`MultiplayerOnly`、`Members`。`Section` 决定分组挂在哪一节，取值为 `CardGroups.Sections` 的元素。`MultiplayerOnly` 只供豁免页加提示，判定不看它。

`Sections` 的顺序就是设置页分节的顺序。前六节对应职业（`ironclad`、`necrobinder`、`defect`、`silent`、`regent`、`fool`），第七节 `cross` 是跨职业，第八节 `other` 收纳不按职业归类的组。0.0.7 之前该数组叫 `Characters`，字段叫 `Character`；改名原因是第 14 组不属于任何职业。文案键 `pgf.char.<分节>` 与 `pgf.section.<分节>` 未改名。

`CardGroups.Build(bool hasFool)` 在建表时按卡池过滤成员：`hasFool` 为假时剔除所有 `CardGroupTable` 里 `Pool == "FoolCardPool"` 的行。`All` 保留 18 个组用于默认值与绑定标识，`Visible` 只保留 `Members.Length > 0` 的组用于设置页与过滤池。0.111 的 `Visible` 为 14 组，「多人专属牌」由 12 张降为 11 张；0.114 为 18 组。规则见 SP-030，取舍见 [ADR-013](../4.ADR/013-设置项按游戏版本显隐.md)。

`GameFeatures.HasFool` 先查 `typeof(CardModel).Assembly.GetType("MegaCrit.Sts2.Core.Models.CardPools.FoolCardPool")`。类型探测抛异常时退回 `ReleaseInfoManager.Instance.SemVer`，`Major > 0` 或 `Minor >= 113` 视为真；两条都失败时返回 `true`。这样 0.111 不加载 Godot 文件接口也能判定。`Minor >= 113` 是 0.113 时代的后备阈值；0.113.1 已停支持，该阈值仍覆盖 0.114 及以后版本。限制：`GetType` 返回 `null` 时不走版本号兜底，直接返回假；未来类型改名会被误判为无愚者。见「偏差与限制」。

`SchemaVersion` 与 `ModSettings.CurrentSchema` 不一致时，`ResetIfOutdated` 把模型整体改写为默认值并落盘，见 SP-024。旧档没有该字段，因此读到 0，首次启动即触发一次重置。新建数据不走这条路径：注册时的 `defaultFactory` 直接把当前版本号写进去。重置日志的 `groups` 与 `filtered` 用当前 `CardGroups.Visible` 和默认值计算，因此 0.114 为 `16/18`、182，0.111 为 `12/14`、137，不打印含隐藏愚者卡的全表 182。

### 分层状态与实际池

持久化状态有两份：`Groups` 是每组的布尔开关，`Exemptions` 是裸卡牌标识的全局豁免名单。分组开关与单卡豁免互不写入。0.0.11 及以前豁免项带分组前缀；0.0.12 改为按卡牌记录；0.0.13 曾把分组开关并入同一集合；0.0.14 恢复分层，但跨组卡的豁免状态仍按卡牌唯一记录。

`FilterState` 提供纯函数：

- `IsExempt`：单卡是否在全局豁免名单内。
- `CountExempt`：本组有多少成员被全局豁免。
- `SetExempt`：单卡加入或移出豁免名单，返回排序去重的新列表。
- `IsGroupEnabled`：分组是否开启；缺键时取 `DefaultEnabled`。
- `DefaultGroups`：18 个分组的默认开关字典。
- `SetGroupEnabled`：改写一个分组开关，返回完整的新字典。
- `BuildPool`：由已开启组与全局豁免重算实际过滤池。
- `CountInPool`：给定成员集合里有多少张在池中。

`ExclusionTable.ExplicitExemptionKeys` 是 16 张显式默认豁免：精神过载、血肉戏法、洁净、唤起、聚变、暴涨、大爆炸、汇流、超能光束、活跃气氛、刻薄、守墓人、捕捉灵魂、降灵、腐蚀波、弹跳药瓶。`DefaultExcludedKeys` 是默认组开关下的初始池，共 182 张。见 SP-021 与 SP-041。

`BIG_BANG` 与 `THE_SMITH` 同属铸造与辉星，`DIRGE` 同属召唤与灵魂。三者在 `Exemptions` 中各只有一条状态；任一页改动后，另一页读同一条。分组开关关闭其中一组时，只要另一组仍开启且该卡未豁免，它仍进入实际池。

### 排除名单的标识形式

`CardGroupTable` 存的是 `ModelId.Entry` 字符串，不是完整 `ModelId`。理由：`Entry` 等于卡牌类名转大写蛇形（`StringHelper.Slugify`），与类别 slug 的写法无关；判定时读 `card.Id.Entry`，不拼接字符串，不产生分配。

该表由 `TOOLS/scripts/build-card-group-table.py` 从 `3.DOCS/024-卡牌名单/` 的 CSV 生成，225 行、去重 222 张、18 个分组。脚本在参考库存在时跑四道核对：卡名存在性、稀有度不在禁止集合、多人限定卡只在多人专属牌组（CSV 文件名仍为 `多人卡牌组.csv`）、跨组重复只有双组卡；不过则以非零码退出、不写盘。参考库缺失时脚本只提示，跳过依赖反编译的核验并继续写盘；这是当前限制，见偏差与 `6.SPEC` 的 SP-023。

### 池门控的数据来源

`CardCreationPatch` 用 `ConditionalWeakTable<CardPoolModel, HashSet<string>>` 按卡池实例缓存「该卡池全部卡牌的 `Entry` 集合」，键为 `player.Character.CardPool`。

不用 `CardModel.Pool` 属性。原因：该属性对 `ModelDb.AllCardPools` 取第一个包含该牌的池，一牌多池时返回值取决于池的枚举顺序；改用「是否属于玩家职业卡池」的成员判断，结果与顺序无关，且严格更保守（多池牌一律保留）。

### 实际过滤池

```
pool = ⋃ 当前版本可见且已开启的分组（成员） − 全局豁免
```

`FilterState.BuildPool` 只遍历 `CardGroups.Visible`，跳过关闭的分组，跳过全局豁免牌。`FilterIndex.Build` 调用它并缓存结果。隐藏分组与当前版本不存在的卡不会进入池。

池不落盘。组开关、单卡开关、启动、重置与版本切换都通过同一构建入口重算。跨组牌只要落在任一已开启组里且未豁免，就会进入池；关闭其中一组不会把另一组仍需要的牌删掉。

0.0.4 曾按判定方式拆成标记集合与显式集合，并减掉一张多人限定卡放行表。0.0.5 把多人限定卡从按标记判定的分组里移走，两个集合不可能相交，于是合并。理由见 [ADR-009](../4.ADR/009-多人卡只进显式名单组.md)，旧构造见 [DOCS/012](../3.DOCS/012-T-分组开关与界面本地化的落地.md) 第四节。

### 设置的存放

`ModSettings` 用 RitsuLib 的数据槽存一个 `SettingsModel`，键 `settings`，文件名 `settings.json`，作用域 `SaveScope.Global`，落盘在 `mod_data/PrismaticGemFilter/`。枚举按数字存，见 `FilterMode` 的成员数值注释。

读取走 `ModSettingsBindings.WithDefault` 包一层默认值。未注册或读取抛异常时回落到默认快照，只记一次日志，不把异常抛进发牌链路。

分组开关从 `GroupsBinding` 的 `Project<Dictionary<string,bool>, bool>` 读取与写入；单卡开关从 `ExemptionsBinding` 的 `Project<List<string>, bool>` 读取与写入。两个父绑定各自独立，跨组卡共用 `CardBindings[entry]`，所以任一组页面改动同一张牌会同步到其他组页面。`GroupDescription` 的动态文本把 `GroupsBinding` 与 `ExemptionsBinding` 都声明为刷新依赖；组开关或单卡状态变化后主行与跨组行都会刷新。

快照 `SettingsSnapshot` 与实际池都按 `ModSettings.Version` 缓存。写入路径统一经过 `ModSettings.Invalidate`，它递增版本号、清空快照，并调 `FilterIndex.Invalidate`。`_version`、`_cached`、`_cachedVersion`、`_excluded`、`_builtVersion` 与 `_activeGroups` 都用 `Volatile` 或 `Interlocked` 发布，见 [DOCS/021](../3.DOCS/021-R-隐式状态机审查.md) 的 S2 与 S3。

`ModSettings.Current` 在构建前捕获版本号；构建完成后只有当前版本号仍等于捕获值时才发布 `_cached` 与 `_cachedVersion`。构建期间发生写入时丢弃本次结果并重试，避免把旧内容标成新版本。`FilterIndex.Build` 使用调用方传入的版本号并随缓存一起发布；若构建期间设置已变，下一次 `Get` 会看到版本不一致并重新构建，不会把旧池当成当前池。

### 界面文案的拼装

三处文案不是从 JSON 直接取的，由 `ModSettings` 里的三个方法在渲染时拼出。

| 方法 | 拼法 | 依据 |
|---|---|---|
| `ExcludeLabel` | `pgf.exclude.prefix` + `pgf.group.<id>.name` | SP-026 |
| `GroupDescription` | `pgf.group.<id>.desc` + `" · "` + 张数 + `" · "` + `pgf.group.filtered` 填入本组贡献数与总张数；组关闭且跨组数大于 0 时追加 `pgf.group.otherFiltered` | SP-028、SP-035、SP-038 |
| 豁免子页标题与行标题 | `pgf.exempt.page.title` 或 `pgf.exempt.row` + `" · "` + 组名 | SP-016 |

三者都用 `ModSettingsText.Dynamic` 包一层闭包。闭包在每次刷新时重新取词，因此切换游戏语言后整行跟着变，不需要重建页面。`GroupDescription` 把 `GroupsBinding` 与 `ExemptionsBinding` 声明为刷新依赖。主行的本组贡献在组开启时等于「成员数 − 本组豁免数」，组关闭时固定为 0；跨组数由 `FilterIndex.CountFilteredMembers` 从实际池算出。张数取自 `CardGroups.Visible` 的成员数组，当前版本不显示的牌不计入。

## 关键流程

一次发牌奖励的候选枚举：

1. 游戏调用 `CardCreationOptions.GetPossibleCards(player)`，返回惰性序列。
2. 后置方法先取设置快照并检查总开关（SP-020），再按判定模式与 `FilterIndex.Get` 做不依赖候选内容的早退。只有确实要过滤时才把惰性序列物化成列表，避免总开关关闭或没有加宽来源时扫描整份候选。
3. 默认模式复刻棱彩宝石的四条早退：持有遗物、带 `IsCardReward`、不带 `NoCardPoolModifications`、卡池不全为无色。第二个模式不设候选内容早退，直接进入逐张判定；是否移除由排除集合与卡池门控决定。
4. `FilterIndex.Get` 取实际过滤池，为空则直接返回。首次取用时按已开启组与全局豁免重算。
5. 取玩家职业卡池的 `Entry` 集合，调 `CardFilter.Apply` 得到保留列表与统计。
6. `Removed == 0` 时原样返回；保留列表为空时打警告并原样返回；否则写回保留列表。
7. 调用方（`CardFactory` 等）继续按稀有度掷骰。

遗物「吃不完的糖」的额外牌走另一条独立流程：

1. 该遗物在 `TryModifyCardRewardOptions` 内新建带 `NoModifyHooks | NoCardPoolModifications` 的嵌套选项，额外抽一张能力牌；主拦截层按设计不处理这个嵌套入口。
2. `LastingCandyPatch.Postfix` 只在原方法返回 `true` 时检查列表末尾新增的那一张牌，复用主拦截层的 `ShouldFilter`、玩家卡池缓存与 `CardFilter.Apply`。
3. 该牌属于其他职业卡池且在实际过滤池内时，补丁删除列表末尾项并把返回值改为 `false`；本职业牌即使标识在排除集合中也由池门控保留。
4. 补丁失败只记日志并保留原奖励；它是可选补丁，失败不阻断主过滤。

第 3 步的两种判据见 `4.ADR/008`。默认模式不满足时直接返回，不调 `CardFilter.Apply`，也不打 Info 日志。

首次实际进入过滤的调用会执行成员自检：按卡池类型核对名单里的成员是否真的在该池中，结果写日志，并按玩家职业卡池缓存。总开关关闭、判定模式早退或池为空时不会自检。用途是暴露名单写错或版本缺卡。

## 失败与降级

- 后置方法整体包在 `try/catch` 里。任何异常都只记日志，不写回 `__result`，发牌链路照常。
- 候选集合过滤后为空时放弃过滤。规则见 `6.SPEC` 的 SP-002。
- 补丁应用失败时由 `ApplyRequiredPatcher` 调用 `DisableMod`，本模组不生效，游戏行为与未安装时一致。
- 设置注册失败时只记日志，发牌仍按默认快照工作。
- 读取架构版本失败或重置写盘失败时只记日志。旧档没有 `Groups` 与 `Exemptions` 时本次运行按默认分层状态工作；若写盘失败，存档仍可能是旧架构，下次启动会再次尝试重置。规则见 SP-024 的注记。
- 本地化资源加载失败时退回调用方提供的 fallback；界面主文案的 fallback 多为英语字面文本。分节标题以 `sectionId`、分组说明以 `group.Id` 作 fallback，资源全缺时这些位置会显示内部标识。规则见 SP-022。当前 14 种语言各 76 个键，缺键时按 `I18N` 规则回退 `eng`。游戏启动早期 `LocManager` 尚未就绪时，`I18N` 可能先按 `TranslationServer` 的 `zh_CN` 取到 `zhs`；设置页首次渲染发生在 `LocManager` 就绪后，会按实际游戏语言重新加载。
- 界面上某张牌在某语言下没有卡名时，显示卡牌标识本身。卡名来自游戏表，不属于本组件。
- 当前版本不缺成员时照常；0.111 缺愚者卡池时，`GameFeatures.HasFool` 返回假，愚者分节（三个分组均为空）、「其他」分节及其唯一分组 `bugged`、以及这四个空组整体隐藏；「多人专属牌」只显示 11 张，其余分组照常工作。规则见 SP-008 与 SP-030。
- `GameFeatures` 的类型探测失败时退回版本号；两条都失败时按含愚者处理，只多显示、不误藏。

## 资源与构建视图

| 项 | 值 |
|---|---|
| 目标框架 | `net9.0` |
| 程序集名 | `PrismaticGemFilter.dll`，必须与清单 `id` 相同 |
| 清单 | `9.SRC/mod_manifest.json`，`has_pck` 为 true |
| 嵌入资源 | `9.SRC/localization/{eng,zhs,zht,jpn,kor,deu,fra,ita,ptb,rus,pol,esp,spa,ind}.json`，逻辑名 `PrismaticGemFilter.localization.<语言>.json` |
| 编译期引用 | 游戏目录 `sts2.dll`、`0Harmony.dll`；创意工坊 RitsuLib 的 `compat/0.114.0/` 与 `shared/` |
| 全部引用 | `Private=false`，不进产物 |
| 展示资源 | `9.SRC/PrismaticGemFilter.pck`，内含 `PrismaticGemFilter/mod_image.png`、`.import` 与 `.ctex` |
| 部署 | 构建后把 DLL、清单与 PCK 合并成一次复制到 `mods/PrismaticGemFilter/`；整体失败时保留「部署未完成」警告 |
| 版本一致性 | 构建前校验清单 `version`、项目 `Version`、`AssemblyVersion`、`FileVersion` 与程序集名；两个程序集版本必须等于 `Version` 加 `.0` |

## 需求追溯

| 需求 | 组件 |
|---|---|
| RQ-001 | 拦截层、判定规则 |
| RQ-002 | 拦截层 |
| RQ-003 | 设置模型、设置页、过滤池 |
| RQ-004 | 游戏能力探测、分组定义、拦截层 |
| RQ-005 | 拦截层、设置模型 |
| RQ-006 | 设置模型、设置页 |
| RQ-007 | 拦截层（无多人专属分支；多人行为未验证） |
| RQ-008 | 判定规则 |
| RQ-009 | 固定表、过滤池、设置页 |
| RQ-010 | 固定表、过滤池 |
| RQ-011 | 分组定义、过滤池 |
| RQ-012 | 拦截层、设置模型 |
| RQ-013 | 拦截层 |
| RQ-014 | 本地化 |
| RQ-015 | 分组定义、固定表 |
| RQ-016 | 设置模型 |
| RQ-017 | 分组定义 |
| RQ-018 | 设置页、本地化 |
| RQ-019 | 分组定义、设置页、本地化 |
| RQ-020 | 分组定义、固定表、设置页、本地化 |
| RQ-021 | 游戏能力探测、分组定义、设置页、过滤池 |
| RQ-022 | 固定表、设置模型、设置页、过滤池 |
| RQ-023 | 状态代数、固定表、设置模型、设置页、过滤池（已废止） |
| RQ-024 | 状态代数、分组定义、固定表、设置模型、设置页、过滤池、本地化 |
| RQ-025 | 分组定义、固定表、设置页、本地化、构建脚本 |
| RQ-026 | 分组定义、固定表、设置页、本地化、构建脚本 |
| RQ-027 | 资源与构建视图、`PrismaticGemFilter.pck` |
| RQ-028 | 分组定义、固定表、设置页、本地化、过滤池 |
| RQ-029 | 分组定义、固定表、设置模型、设置页、过滤池 |
| RQ-030 | 拦截层、额外牌拦截、设置模型、过滤池、构建脚本 |

## 偏差与限制

- 判定规则按「是否属于玩家职业卡池」实现，未使用 `CardModel.Pool` 的相等比较。两者在单池归属时等价；多池归属时本实现保留，属 SP-004 允许范围。
- 候选集合在真正需要过滤时被物化。原实现先物化再检查总开关与判定模式；0.0.24 起早退发生在物化之前，因此没有加宽来源或总开关关闭时不再枚举整份候选。实际过滤时集合内容不变，只多了这次枚举。
- 0.0.2 的拦截层没有遗物判定，只有「候选是否被加宽」，曾使万花筒、海玻璃、色彩哲学家、角色卡修正器四处来源在未持有棱彩宝石时被误删。0.0.3 已按 `4.ADR/008` 修掉，历史记录见 `3.DOCS/010-E`。
- 设置作用域取 `SaveScope.Global`。`SaveScope.Profile` 在档案就绪前读取会抛异常，两个已找到的样例模组都用 Global。条款见 SP-018。
- 多人限定卡的归属靠名单保证，不用运行期的 `MultiplayerConstraint` 属性。代价是模组读不到该属性，若某个未来版本把普通卡改成多人限定，本模组察觉不到，只能靠重新跑名单门禁发现。见 ADR-009 的代价一节。
- 默认豁免清单是代码常量，与名单一样不随游戏版本变化。0.114.0 的稀有度与多人限制已核对，0.111.0 继续沿用同一名单规则，见 `3.DOCS/013-T`。
- 分组开关是独立状态，不是单卡状态的聚合。关闭一组不修改该组单卡豁免，重新打开也不会清除原有的单卡调整。取舍见 [ADR-016](../4.ADR/016-分组开关与卡牌豁免分层.md)。
- 分组说明主行的「本组过滤」只表示本组开关的贡献。组关闭时固定为 0；组内跨组牌可能仍被其他开启组过滤，必须看第二行。这个口径由 SP-035 与 SP-038 固定。
- 0.111 的默认实际池为 137 张，0.114 为 182 张；`Groups` 保留 18 个分组的开关，`Exemptions` 保留 16 张默认豁免。0.113 自 2026-11-30 起不再支持。
- 设置层状态与实际发牌可能因总开关、判定模式、本职业卡池门控与空结果回退而不同。它们是作用域覆盖，不是第二份卡牌状态，见 [DOCS/021](../3.DOCS/021-R-隐式状态机审查.md) 的 S9。
- `GameFeatures.HasFool` 的 `GetType` 返回 `null` 时直接返回假，不查版本号；未来 `FoolCardPool` 改名会把含愚者的版本误判为无愚者。确认方法：改名后启动并检查 `[compat] fool=` 行。修复方向：`null` 时也走 `SemVer` 兜底；本轮只登记，不改代码。
- 模组自身的显示名与页面标题取自嵌入资源，不合并进游戏的本地化表。因此游戏模组列表里的名字仍是清单的 `name` 字段，与界面内标题可能不一致。0.0.22 起 `pgf.mod.name` 与 `pgf.page.title` 是固定标题：`zhs`、`zht` 为「棱彩宝石过滤」，其余语言为 `Prismatic Gem Filter`；它们不随普通文案逐语言翻译。规则见 SP-022。

## 变更记录

| 时间 | 变更 |
|---|---|
| 2026-11-15 05:10 | 建立骨架，登记计划组件与职责边界 |
| 2026-11-15 17:57 | 回填最小工程的四个组件与源码符号，补数据设计、关键流程、构建视图与偏差 |
| 2026-11-15 19:37 | 拦截层职责改为按模式判定；新增判定模式组件；关键流程补第 2 步；偏差登记 SP-005 违约 |
| 2026-11-15 20:55 | 判定模式组件落地为 `ModSettings` 与 `FilterMode`。补设置存放一节。关键流程改为五条判据。偏差标记已修复 |
| 2026-11-15 23:22 | 项目版本 0.0.4。新增分组定义、固定表、排除索引、设置页、本地化五个组件。补落盘模型、豁免键、两个排除集合、构建视图的嵌入资源。关键流程补总开关、索引与自检。追溯表补 RQ-006、RQ-009 至 RQ-011、RQ-014 |
| 2026-11-16 19:30 | 项目版本 0.0.5。排除索引合并为一个集合，两个排除集合一节改写为排除集合。固定表去掉多人限定卡放行表。落盘模型补 `SchemaVersion` 与重置行为。名单规模改为 166 行 164 张并登记四道门禁。追溯表补 RQ-015、RQ-016。偏差改写多人限定的代价 |
| 2026-11-16 21:00 | 项目版本 0.0.6。设置页职责补文案拼装。新增界面文案的拼装一节，登记三个拼装方法与 `ModSettingsText.Dynamic` 的刷新方式。追溯表补 RQ-018 |
| 2026-11-16 22:44 | 项目版本 0.0.7。新增第 14 组「现版本有 bug 的牌」与第七个分节 `other`。`Characters`、`Character` 改名为 `Sections`、`Section`，`CardGroup` 增加 `MultiplayerOnly` 字段。补「分组与分节」一节。文案拼装表补单复数。追溯表补 RQ-019。修正头部仍写 0.0.5 的滞后 |
| 2026-11-17 01:55 | 项目版本 0.0.8。分组数改为 15，名单规模改为 178 行 176 张。落盘一节补架构版本升到 2 的原因（默认豁免变化与加组的区别）。追溯表补 RQ-020 |
| 2026-11-18 19:16 | 项目版本 0.0.11。新增游戏能力探测组件 `GameFeatures`，分组定义按 `FoolCardPool` 过滤成员并派生 `Visible`。设置页与排除索引改用可见分组。名单规模改为 180 行 178 张，默认豁免 11 条。关键流程的默认判据由五条改为四条。追溯表补 RQ-021 |
| 2026-11-18 19:57 | 项目版本 0.0.12。豁免键改为裸卡牌标识，跨组卡共享绑定，设置架构版本升到 4。暴涨移回球牌组，默认豁免改为 10 条。补 0.111.1 实机加载与对局内过滤数据。追溯表补 RQ-022 |
| 2026-11-18 20:22 | 项目版本 0.0.13。设置模型合并为 `Filtered` 单一卡牌状态，分组开关改为聚合视图与批量命令；新增状态代数组件与默认排除表；架构版本升到 5。分组与单卡绑定共用父绑定，`x/y` 说明行随 `FilteredBinding` 刷新。补快照与索引的 Volatile 发布。追溯表补 RQ-023，偏差登记批量命令代价与隐藏卡存储 |
| 2026-11-19 01:41 | 项目版本 0.0.14。恢复 `Groups` 与 `Exemptions` 两份独立状态，实际池由 `FilterState.BuildPool` 重算；分组说明改为主行本组贡献，组关闭且跨组过滤时追加第二行；架构版本升到 6。补 0.113.1 无头、默认场景与跨组场景数据。追溯表补 RQ-024，RQ-023 标记废止 |
| 2026-11-19 02:04 | 文档审计：追溯表补 RQ-005、RQ-007，RQ-004 改为实际组件，RQ-024 补本地化；依赖图补过滤池与设置页的边；修正分节描述、第二个模式流程、自检时机、本地化 fallback、参考库缺失时的门禁限制、`Exemptions` 说明；登记 `HasFool` 类型改名限制。不改设计与代码 |
| 2026-11-24 00:49 | 项目版本 0.0.15。新增 `soul` 分组，非多人灵魂牌 9 张；多人灵魂牌 2 张加入多人组；`DIRGE` 成为第三个跨组卡。默认豁免增至 13 张，分组数 16，默认池 126，0.111 可见池 104；架构版本升到 7。名单迁入 `3.DOCS/024-卡牌名单/`，新增文档生成脚本。追溯表补 RQ-025 |
| 2026-11-30 18:40 | 项目版本 0.0.16。支持版本改为 0.111 与 0.114，编译基线改为 RitsuLib 0.114 / 0.6.16。新增 `ironclad` 分组与分节，12 张显式名单，默认勾选、无豁免；名单按 0.114 更新：`TWIN_SHOT` 替换 `RAPID_SHOT`，加入 `OPTIMISM`。分组数 17，默认启用 13，名单 204 行 / 201 张，默认池 139，0.111 可见池 116。追溯表补 RQ-026 |
| 2026-11-30 19:14 | 文档口径同步。当前支持范围只保留 0.111.x 与 0.114.x；0.113.1 的无头、场景与性能记录只作历史取证。代码与设计未变 |
| 2026-11-30 19:41 | 0.111.1 的 0.0.16 实机复测通过：`fool=False`、`groups=10/13`、`entries=166`、`filtered=116`、`pages=14`；57 次过滤、完整自动局 victory、退出码 0。设计未变 |
| 2026-12-01 00:35 | 项目版本 0.0.17。`arrow` 改为默认勾选，`VITRIOL` 加入默认豁免；默认启用 14 组、默认豁免 14 张，0.114 默认池 151，0.111 可见池 116；架构版本升到 8。设置页过滤时机说明加入飞溅提示，作者改为两行。设计结构未变 |
| 2026-12-01 04:46 | 文档同步。项目版本改为 0.0.18；补 0.0.18 的文案变更记录；设计与代码未变 |
| 2026-12-01 06:51 | 项目版本 0.0.19。新增 `ethereal` 虚无牌组 6 张，默认勾选、无默认豁免；默认启用 15 组，默认池 157，0.111 可见池 122，分组 18、0.111 可见 14。新增独立 `PrismaticGemFilter.pck` 承载 Mod 信息页封面，`has_pck=true`；设置页封面方案移除。追溯表补 RQ-027、RQ-028 |
| 2026-12-01 21:53 | 项目版本 0.0.20。辉星牌补入 `CHILD_OF_THE_STARS`，成员 28 张；名单 211 行、去重 208 张，默认池 158，0.111 可见池 123。分组数、默认启用数与架构版本不变。追溯表补 RQ-003 的星牌行，规范新增 SP-045 |
| 2026-12-02 02:25 | 项目版本 0.0.21。本地化资源扩到 14 种语言，各 76 个键；`esp` 与 `spa` 分开，`ind` 单独。更新失败与降级说明：缺键回退 `eng`，启动早些时候可能先取 `zhs`，设置页渲染时按 `LocManager` 重载。追溯表 RQ-014 不变 |
| 2026-12-02 02:49 | 项目版本 0.0.22。`pgf.mod.name` 与 `pgf.page.title` 改为固定标题：`zhs`、`zht` 为「棱彩宝石过滤」，其余语言为 `Prismatic Gem Filter`。其余 74 个文案键仍按 14 种语言加载，界面组件的取词路径不变 |
| 2026-12-02 03:31 | 项目版本 0.0.23。`poison` 改为默认勾选；`CORROSIVE_WAVE` 与 `BOUNCING_FLASK` 加入默认豁免，默认豁免 16 张，默认池 168，0.111 可见池 133；架构版本升到 9，旧档首次启动重置。组件边界与取词路径不变 |
| 2026-12-02 07:20 | 项目版本 0.0.24。新增 `LastingCandyPatch`，只处理「吃不完的糖」额外追加的能力牌；`CardCreationPatch.Postfix` 改为先判定后物化；`ModSettings.Current` 按构建前版本号发布快照；重置日志按可见池计数；构建合并三份部署文件并扩展版本校验。设置架构版本与默认值不变 |
| 2026-12-03 20:18 | 项目版本 0.0.25。辉星牌补入 `GENESIS` 与 `STARDUST`，成员 28 → 30；名单 213 行、去重 210 张，默认池 168 → 170，0.111 可见池 133 → 135。组件边界、取词路径、设置架构与默认开关不变 |
| 2026-12-03 20:40 | 项目版本 0.0.26。铸造牌补入 `PARRY` 与 `SWORD_SAGE`，成员 11 → 13；名单 215 行、去重 212 张，默认池 170 → 172，0.111 可见池 135 → 137。判据新增「引用或强化 `SovereignBlade`」，组件边界、取词路径、设置架构与默认开关不变 |
| 2026-12-03 21:12 | 项目版本 0.0.27。箭矢牌补入 `ARCHERY`、`BRACE`、`DISLIKE_YOU`、`HONING`、`NOCK`、`QUIETUS`、`QUIVER`、`SHOW_OFF`、`WHISTLING_ARROWS`、`YAH`，成员 13 → 23；名单 225 行、去重 222 张，默认池 172 → 182，0.111 可见池 137 不变。判据新增瞄准、箭矢位、箭矢强化、射击/松脱响应，组件边界、取词路径、设置架构与默认开关不变 |
