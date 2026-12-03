# 构建产物登记

## 当前状态

已保存 0.0.27、0.0.26 与 0.0.25 的构建产物；0.0.24 已于 2026-12-03 21:23 移入回收站，0.0.23 已于 2026-12-03 20:55 移入回收站，0.0.22 已于 2026-12-03 20:33 移入回收站，0.0.21 已于 2026-12-02 07:32 移入回收站。按规则只保留最近三个版本；0.0.20、0.0.19 与 0.0.18 已移入回收站。

| 放入时间 | 文件名 | 版本号 | 大小（KB） | 说明 |
|---|---|---|---|---|
| 2026-12-03 22:03 | `0.0.27/PrismaticGemFilter-0.0.27.zip` | 0.0.27 | 1022.9 | GitHub Release 安装包；含 DLL、PCK、清单，解压到 `mods/PrismaticGemFilter/`，SHA-256 `900a3ad8f10e739ea57d43ad9b7dcab9eb99437d34eb231d4475a45b3fdb19e4` |
| 2026-12-03 21:23 | `0.0.27/PrismaticGemFilter.dll` | 0.0.27 | 124.5 | Release 程序集，`FileVersion=0.0.27.0`，`ProductVersion=0.0.27+143edcab`；箭矢牌补入十张联动牌；SHA-256 `bbf00cf6e8c904fbdf44e9e122db890d22cf9a1b456e8c1c0e77deddd1031260` |
| 2026-12-03 21:23 | `0.0.27/mod_manifest.json` | 0.0.27 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-03 21:23 | `0.0.27/PrismaticGemFilter.pck` | 0.0.27 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |
| 2026-12-03 20:53 | `0.0.26/PrismaticGemFilter.dll` | 0.0.26 | 124.0 | Release 程序集，`FileVersion=0.0.26.0`，`ProductVersion=0.0.26+d75eff3`；铸造牌补入剑圣与招架；SHA-256 `bafe081a766ee890456f20c492d5e78de0f4585b2018be795c0cea06866caeac` |
| 2026-12-03 20:53 | `0.0.26/mod_manifest.json` | 0.0.26 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-03 20:53 | `0.0.26/PrismaticGemFilter.pck` | 0.0.26 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |
| 2026-12-03 20:29 | `0.0.25/PrismaticGemFilter.dll` | 0.0.25 | 124.0 | Release 程序集，`FileVersion=0.0.25.0`，`ProductVersion=0.0.25+d19bf09`；辉星牌补入创世纪与星尘；SHA-256 `6679c23e4fc4d8a4f48214e945ff1f88a0c8dc9b185c55047828b9b7d6dd81ef` |
| 2026-12-03 20:29 | `0.0.25/mod_manifest.json` | 0.0.25 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-03 20:29 | `0.0.25/PrismaticGemFilter.pck` | 0.0.25 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |

## 规则

只保留最近三个版本的成品。打包前必须先比对文件名与程序集内的版本号。
