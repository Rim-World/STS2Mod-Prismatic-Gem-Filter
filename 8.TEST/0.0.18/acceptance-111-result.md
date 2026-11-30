# 0.111.1 A4/A5/A7 验收摘要

- 测试时间：2026-12-01
- 游戏：0.111.1
- 模组：0.0.18
- 测试门：0.0.3
- 详细分析：`3.DOCS/031-T-0.111-A4A5A7验收.md`
- 证据断言：`acceptance-check.txt`，15 个退出码 0，全部 PASS

## 结果

| 组 | 结果 | 关键证据 |
|---|---|---|
| A4-1 猎杀 | 通过 | `gate-hunt-2-console.log`，战斗后 2 组奖励、6 条过滤 |
| A4-2 水晶球 | 通过 | `gate-crystal-3-console.log`，3 组奖励、9 条过滤 |
| A4-3 试炼 | 通过 | `gate-trial-console.log`，2 组奖励、6 条过滤 |
| A4-4 Blitz | 阻塞 | 0.111.1 无 `GameMode.Blitz`，需 0.114.0 |
| A5-1 普通商店 | 通过 | `gate-shop-console.log`，商店段无过滤 |
| A5-2 普通事件 | 通过 | `gate-event-console.log`，学习给 1 张牌、无过滤 |
| A5-3 万花筒 | 通过 | `gate-kaleido-console.log`，6 条候选探针、无过滤 |
| A5-4 海玻璃 | 通过 | `gate-seaglass-console.log`，3 组各 5 张、无过滤 |
| A5-5 色彩哲学家 | 通过 | `gate-colorful-console.log`，3 组各 3 张、无过滤 |
| A5-6 角色卡修正器 | 部分完成 | `gate-character-console.log`，修正器分支过滤 12 张；完整自定义模式未执行 |
| A7 星系仪 | 通过 | `gate-orrery-console.log`，5 组、15 条过滤 |
| A7 遗失宝箱 | 通过 | `gate-lostcoffer-console.log`，1 组、3 条过滤 |
| A7 玻璃眼 | 通过 | `gate-glasseye-console.log`，5 组、15 条过滤 |
| A7 祈祷轮 | 通过 | `gate-prayer-2-console.log`，2 组、6 条过滤 |
| A7 白星 | 通过 | `gate-white-console.log`，2 组、6 条过滤 |
| A7 梦境捕手 | 通过 | `gate-dream-2-console.log`，1 组、3 条过滤 |

## 结论

- 0.111.1 上可执行的 A4、A5、A7 项已完成。
- A4-4 需要 0.114.0；A5-6 只完成修正器分支。
- 测试门已移出游戏目录，设置已恢复，游戏进程已关闭。
