# 0.0.24 在 0.111.1 的「吃不完的糖」额外牌补测

- 时间：2026-12-02 18:25 至 18:27
- 游戏：v0.111.1，`release_info.json` 的 `branch=v0.111.1`
- 模组：0.0.24，`patches=2/2`
- 测试门：`AutoSlayGate` 0.0.3，`8.TEST/0.0.24/AutoSlayGate111`
- 命令：`GATE_CASE=lasting SteamAppId=2868840 ./SlayTheSpire2.exe --headless --autoslay --seed=LAST111`
- 角色：储君（由种子决定）
- 持有遗物：`PRISMATIC_GEM`、`LASTING_CANDY`
- 退出码：0

## 判据

| 判据 | 结果 |
|---|---|
| 加载 | `Version=0.0.24.0`、`[compat] fool=False source=type`、`patches=2/2` |
| 设置注册 | `groups=12/14`、`entries=173`、`filtered=133`、`exemptions=16`、`schema=9` |
| 直接探针 `DEFRAGMENT` | 删除：`result=False`、`count=0`，日志 `source=lasting_candy removed=1 otherPool=1` |
| 直接探针 `BARRICADE` | 保留：`result=True`、`count=1`、`ids=BARRICADE` |
| 真实遗物路径 | 20 次生成，4 次被删除，16 次保留 |
| 被删除的真实额外牌 | `COUNTDOWN` 2 次、`ACCELERANT` 2 次 |
| 保留样本 | `INFLAME`、`SMOKESTACK`、`PHANTOM_BLADES`、`CHILD_OF_THE_STARS`、`PANACHE`、`FASTEN`、`FEEL_NO_PAIN`、`HAILSTORM`、`SUBROUTINE`、`SLEIGHT_OF_FLESH`、`BULK_UP`、`LOOP`、`LETHALITY` |
| 本职业门控 | `CHILD_OF_THE_STARS` 属于储君卡池且在辉星排除池中，真实路径保留；另两张删除项 `COUNTDOWN` 与 `ACCELERANT` 均属其他职业卡池 |
| 设置文件 | 测试前后 SHA-256 均为 `33a09e544b15e3fe5f007686875934be323985451721824bf73fe3d47c626038` |
| 收尾 | 测试门已移出游戏 `mods/`，游戏进程已结束 |

## 证据

- `lasting-candy-111-console-20261202.log`
- `lasting-candy-111-godot-20261202.log`
- `lasting-candy-111-exit-20261202.txt`
- `build-gate-111-lasting-20261202.log`
- `settings-before-lasting-111-20261202.txt`

## 限制

- 真实路径生成 20 次，未覆盖全部可能的额外能力牌。
- 未做无棱彩宝石的 0.111.1 对照；该对照在 0.114.0 已完成。
- 设置页实际渲染本轮未重新目视；用户已另行完成目视。
