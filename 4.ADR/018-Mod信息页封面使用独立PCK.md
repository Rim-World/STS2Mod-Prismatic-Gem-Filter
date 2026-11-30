# Mod 信息页封面使用独立 PCK

- 状态：已接受
- 日期：2026-12-01
- 项目版本：0.0.19
- 相关文件：`9.SRC/mod_manifest.json`、`9.SRC/PrismaticGemFilter.pck`、`TMP/0.0.19/pck-project/`

## 背景

用户要求把 1∶1 封面放到游戏自带的 Modding 信息页，不是 RitsuLib 模组设置页。游戏源码 `NModInfoContainer.Fill` 读取固定路径 `res://{mod.id}/mod_image.png`。

本模组此前只有 DLL 与清单，`has_pck` 为 `false`。散装 `mod_image.png` 不在 `res://` 中，`ResourceLoader.Exists` 找不到它；必须由 Godot 加载 PCK 后提供。

## 决策

使用独立 `PrismaticGemFilter.pck` 承载 `PrismaticGemFilter/mod_image.png`、对应 `.import` 与导入后的 `.ctex`；`mod_manifest.json` 的 `has_pck` 改为 `true`。PCK 只放展示资源，不放代码、配置或存档。RitsuLib 设置页不再加入封面区域。

## 备选方案

- 在 RitsuLib 设置页用 `AddImage` 显示封面：用户明确纠正为 Modding 信息页，否决；同时增加 DLL 中的图片资源与 Godot UI 依赖。
- 散装 `mod_image.png`：不进入 `res://`，游戏找不到封面，否决。
- 运行期由 DLL 写临时 PCK 并加载：增加运行时文件生命周期与失败面，收益为零，否决。
- 不提供封面：不满足用户要求，否决。

## 后果

- 发布包与安装目录必须同时包含 DLL、清单和 `PrismaticGemFilter.pck`。
- PCK 文件名必须是模组 ID 加 `.pck`；内部图片路径必须是 `res://PrismaticGemFilter/mod_image.png`。
- 封面变化时必须重新用 Godot 4.5.1 导入并生成 PCK；不能只替换散装 PNG。
- `has_pck` 必须与 PCK 的存在保持一致；缺少 PCK 时游戏 Mod 信息页没有封面，但不影响过滤。
- PCK 只承载展示资源，不改变过滤行为、设置格式或存档。
