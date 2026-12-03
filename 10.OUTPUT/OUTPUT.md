# 构建产物登记

## 当前状态

已保存 0.0.25、0.0.24、0.0.23 与 0.0.22 的构建产物；0.0.21 已于 2026-12-02 07:32 移入回收站。按规则只保留最近三个版本；0.0.22 已超出保留窗口，等待用户确认后移入回收站。0.0.20、0.0.19 与 0.0.18 已移入回收站。

| 放入时间 | 文件名 | 版本号 | 大小（KB） | 说明 |
|---|---|---|---|---|
| 2026-12-03 20:29 | `0.0.25/PrismaticGemFilter.dll` | 0.0.25 | 124.0 | Release 程序集，`FileVersion=0.0.25.0`，`ProductVersion=0.0.25+d19bf09`；辉星牌补入创世纪与星尘；SHA-256 `6679c23e4fc4d8a4f48214e945ff1f88a0c8dc9b185c55047828b9b7d6dd81ef` |
| 2026-12-03 20:29 | `0.0.25/mod_manifest.json` | 0.0.25 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-03 20:29 | `0.0.25/PrismaticGemFilter.pck` | 0.0.25 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |
| 2026-12-02 19:22 | `0.0.24/PrismaticGemFilter-0.0.24.zip` | 0.0.24 | 1021.5 | GitHub Release 安装包；含 DLL、PCK、清单，解压到 `mods/PrismaticGemFilter/`，SHA-256 `c10b32526346e17825d0be5bad806b9364a1adab2ee82b0c6c31f1415417f7ef` |
| 2026-12-02 07:22 | `0.0.24/PrismaticGemFilter.dll` | 0.0.24 | 123.5 | Release 程序集，`FileVersion=0.0.24.0`，`ProductVersion=0.0.24+5b276149`；审计整改 |
| 2026-12-02 07:22 | `0.0.24/mod_manifest.json` | 0.0.24 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-02 07:22 | `0.0.24/PrismaticGemFilter.pck` | 0.0.24 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |
| 2026-12-02 03:40 | `0.0.23/PrismaticGemFilter.dll` | 0.0.23 | 122.0 | Release 程序集，`FileVersion=0.0.23.0`；中毒牌默认勾选，两牌默认豁免 |
| 2026-12-02 03:40 | `0.0.23/mod_manifest.json` | 0.0.23 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-02 03:40 | `0.0.23/PrismaticGemFilter.pck` | 0.0.23 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |
| 2026-12-02 03:04 | `0.0.22/PrismaticGemFilter.dll` | 0.0.22 | 122.0 | Release 程序集，`FileVersion=0.0.22.0`；标题固定为 2 个键的中英值 |
| 2026-12-02 03:04 | `0.0.22/mod_manifest.json` | 0.0.22 | 0.6 | 模组清单，`has_pck=true` |
| 2026-12-02 03:04 | `0.0.22/PrismaticGemFilter.pck` | 0.0.22 | 982.2 | Mod 信息页 1∶1 封面 PCK，方案3，1200×1200 |

## 规则

只保留最近三个版本的成品。打包前必须先比对文件名与程序集内的版本号。
