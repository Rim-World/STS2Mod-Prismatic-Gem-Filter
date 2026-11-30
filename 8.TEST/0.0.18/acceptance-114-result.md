# 0.114.0 A4-4 与 A5-6 验收摘要

- 日期：2026-12-01 04:00
- 游戏：`v0.114.0`，`release_info.json` 的 `commit=a7b9a9c0`
- 模组：`0.0.18`
- 测试门：`0.0.4`（`AutoSlayGate114/`）
- 判据：`acceptance-check-114.txt` 14 项全部 PASS。

## A4-4 Blitz

- 种子 `GATE114BLITZ2`，铁甲战士，`--mode=blitz`，`--fast-mode=Instant`。
- 开局十选三：10 条候选探针均为 85 张本职业牌；奖励 10 张；无 `[filter]`。
- 第一个商店：`candidates=514 removed=139 kept=375 poolGate=12 otherPool=429`；奖励 3 张；`Finished Shop room`；后续继续推进。
- 退出码：0。
- 证据：`gate-blitz114-console.log`、`gate-blitz114-autoslay.log`、`gate-blitz114-exit.txt`。

## A5-6 角色卡修正器

- 测试门用 `NGame.StartNewSingleplayerRun(..., isCustomGame: true)` 启动自定义对局；铁甲战士，修正器 `CHARACTER_CARDS`，目标角色静默猎手；`shouldSave: false`。
- 实际奖励调用：`CardFactory.CreateForReward(me, 3, options)`；选项带 `IsCardReward`，不带 `NoCardPoolModifications`。
- 日志：`custom isCustom=True mode=Standard modifiers=CHARACTER_CARDS character=IRONCLAD`。
- 过滤：`candidates=514 removed=139 kept=375 poolGate=12 otherPool=429`；奖励 3 张中 2 张为他职业牌。
- 退出码：0；出现 `[case] quitting`。
- 限制：未点击自定义模式界面，未截图。
- 证据：`gate-custom114-console.log`、`gate-custom114-exit.txt`。

## 环境

- 测试门已从游戏 `mods/` 移出；游戏进程已关闭。
- `settings.save` 与 `PrismaticGemFilter/settings.json` 的 SHA-256 前后相同。
- 构建：0 错误，3 个可空/未等待警告。

详细分析：`3.DOCS/032-T-0.114-A4A4A5A6补测.md`。
