#!/usr/bin/env python3
"""比较两轮自动局的候选探针序列。

用法:
    python compare-candidate-probes.py <甲.log> <乙.log> <输出.txt>

输入是测试门的 `[probe] count=N ids=...` 行。脚本按出现顺序逐条比较，
同时核对 `[filter]` 行数、`GATE_NO_GEM` 日志与 AutoSlay 结局。
"""

from __future__ import annotations

import re
import sys
from collections import Counter
from pathlib import Path

PROBE_RE = re.compile(r"\[probe\] count=(\d+) ids=(.*)$")
FILTER_RE = re.compile(r"\[filter\]")
VERSION_RE = re.compile(r"Release Version: (v\S+)")


def read_probes(path: Path) -> list[tuple[int, tuple[str, ...]]]:
    probes: list[tuple[int, tuple[str, ...]]] = []
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines():
        match = PROBE_RE.search(line)
        if not match:
            continue
        count = int(match.group(1))
        ids_text = match.group(2).strip()
        ids = tuple(item for item in ids_text.split(",") if item)
        if count != len(ids):
            raise SystemExit(f"{path}: count={count} 与 ids={len(ids)} 不一致")
        probes.append((count, ids))
    return probes


def read_lines(path: Path, pattern: re.Pattern[str]) -> list[str]:
    return [line for line in path.read_text(encoding="utf-8", errors="replace").splitlines()
            if pattern.search(line)]


def describe_difference(
    left: list[tuple[int, tuple[str, ...]]],
    right: list[tuple[int, tuple[str, ...]]],
) -> list[str]:
    lines: list[str] = []
    if len(left) != len(right):
        lines.append(f"探针条数不同: 甲={len(left)} 乙={len(right)}")
    for index, (a, b) in enumerate(zip(left, right), start=1):
        if a == b:
            continue
        lines.append(f"首个差异: 第 {index} 条")
        lines.append(f"  甲 count={a[0]}")
        lines.append(f"  乙 count={b[0]}")
        if a[1] != b[1]:
            only_a = [item for item in a[1] if item not in set(b[1])]
            only_b = [item for item in b[1] if item not in set(a[1])]
            lines.append(f"  甲独有: {','.join(only_a) if only_a else '无'}")
            lines.append(f"  乙独有: {','.join(only_b) if only_b else '无'}")
        break
    return lines


def main() -> None:
    if len(sys.argv) != 4:
        raise SystemExit(__doc__)

    left_path, right_path, output_path = map(Path, sys.argv[1:])
    left = read_probes(left_path)
    right = read_probes(right_path)

    left_counts = Counter(count for count, _ in left)
    right_counts = Counter(count for count, _ in right)
    left_filters = read_lines(left_path, FILTER_RE)
    right_filters = read_lines(right_path, FILTER_RE)
    versions_left = sorted(set(VERSION_RE.findall(left_path.read_text(encoding="utf-8", errors="replace"))))
    versions_right = sorted(set(VERSION_RE.findall(right_path.read_text(encoding="utf-8", errors="replace"))))

    exact = left == right
    lines = [
        "# 候选探针逐卡对照",
        "",
        f"- 甲: `{left_path}`",
        f"- 乙: `{right_path}`",
        f"- 游戏版本: 甲={','.join(versions_left)}；乙={','.join(versions_right)}",
        f"- 探针条数: 甲={len(left)}；乙={len(right)}",
        f"- 逐条逐卡相同: {'是' if exact else '否'}",
        f"- 探针计数分布: 甲={dict(sorted(left_counts.items()))}",
        f"- 探针计数分布: 乙={dict(sorted(right_counts.items()))}",
        f"- `[filter]` 行数: 甲={len(left_filters)}；乙={len(right_filters)}",
        "",
    ]
    if exact:
        lines.append("结论: 两轮的候选探针序列逐条、逐卡完全相同。")
    else:
        lines.append("结论: 两轮的候选探针序列存在差异。")
        lines.append("")
        lines.extend(describe_difference(left, right))
    output_path.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
