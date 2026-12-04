#!/usr/bin/env python3
"""Export Assets/Ink/*.ink as a bilingual Chinese/English script (Markdown).

The "//中" comment above each English line in Ink is the Chinese tone draft. This script lays out
every knot in timeline order as a "speaker | Chinese | English | staging" table.

The exported script is a working document for the (Chinese-speaking) writer, so its headings and
labels below are intentionally in Chinese. The game itself ships English text only.

Usage: python3 Tools/ink_to_script.py [output path]
"""
import re
import sys
from pathlib import Path

INK_DIR = Path(__file__).resolve().parent.parent / "Assets" / "Ink"
FILES = ["screens", "awake", "doctor", "letters", "objects", "doubt", "pools"]

SPEAKERS = {"player": "我（Adam）", "doctor": "博士"}
MIRROR = ["年轻", "中年", "老人", "衰朽", "衰朽＋金属骨架闪现", "触手"]

# (section title, trigger description, list of (knot, label)); labels are Chinese by design
SECTIONS = [
    ("阶段一 · 启动（0:00–0:01）", None, [
        ("screen_notice", "点击开始后的提示屏"),
        ("screen_principle", "黑屏逐字打出守则，光标闪烁"),
    ]),
    ("阶段二 · 苏醒（0:01–0:05）", "主角独自在书房，博士不在。", [
        ("awake_first_thought", "时间轴 0:01:03"),
        ("awake_alone", "时间轴 0:03:00"),
        ("hint_year", "时间轴 0:03:30 · 左上角提示（{ship_year} = 已游玩秒数 = 飞船年）"),
    ]),
    ("阶段三 · 博士出现（0:05）", None, [
        ("doctor_intro", "时间轴 0:05:00，同时弹出情报 1"),
    ]),
    ("阶段四 · 航行（0:05–1:35）", "每 10 分钟一封信，关闭信件时触发反应对话；两封信之间是幕间对话。", [
        ("letter_01", "情报 1 · 寻找新家 · 航行第 300 年 · 系统日志"),
        ("letter_01_reaction", "关闭情报 1 时"),
        ("interlude_10", "幕间 · 时间轴 0:10"),
        ("letter_02", "情报 2 · 航速 · 航行第 900 年 · 系统日志"),
        ("letter_02_reaction", "关闭情报 2 时"),
        ("interlude_20", "幕间 · 时间轴 0:20"),
        ("letter_03", "情报 3 · 人类科技 · 航行第 1500 年 · 系统日志"),
        ("letter_03_reaction", "关闭情报 3 时"),
        ("interlude_30", "幕间 · 时间轴 0:30"),
        ("letter_04", "情报 4 · 休眠循环 · 航行第 2100 年 · 档案报告"),
        ("letter_04_reaction", "关闭情报 4 时"),
        ("interlude_40", "幕间 · 时间轴 0:40 · 寓言一：忒修斯之船"),
        ("letter_05", "情报 5 · 博士身世 · 航行第 2700 年 · 档案报告（书信体）"),
        ("letter_05_reaction", "关闭情报 5 时"),
        ("interlude_50", "幕间 · 时间轴 0:50"),
        ("letter_06", "情报 6 · 唯心宇宙 · 航行第 3300 年 · 学术摘要"),
        ("letter_06_reaction", "关闭情报 6 时"),
        ("interlude_60", "幕间 · 时间轴 1:00 · 寓言二：洞穴里的人"),
        ("letter_07", "情报 7 · 地球现状 · 航行第 3900 年 · 新闻快报"),
        ("letter_07_reaction", "关闭情报 7 时"),
        ("interlude_70", "幕间 · 时间轴 1:10"),
        ("letter_08", "情报 8 · 意识推进 · 航行第 4500 年 · 技术文档（开始有涂改）"),
        ("letter_08_reaction", "关闭情报 8 时"),
        ("interlude_80", "幕间 · 时间轴 1:20"),
        ("letter_09", "情报 9 · 博士手稿 · 航行第 5100 年 · 手写稿（首次出现 EMET）"),
        ("letter_09_reaction", "关闭情报 9 时"),
        ("interlude_90", "幕间 · 时间轴 1:30"),
    ]),
    ("阶段五 · 疑虑与走进玻璃（1:35–1:48）", "doubt_final 最后一句结束后主角失控，自己走向玻璃。", [
        ("letter_10", "情报 10 · 宗教（伪）· 年份无法读 · 乱码"),
        ("letter_10_reaction", "关闭情报 10 时"),
        ("doubt_01", "时间轴 1:37"),
        ("doubt_02", "时间轴 1:40"),
        ("doubt_03", "时间轴 1:43"),
        ("doubt_04", "时间轴 1:45:30"),
        ("doubt_final", "时间轴 1:48 · 全剧关键一拍"),
    ]),
    ("阶段六 · 麦田（1:48–1:52，3D）", "无对话。只有黑屏文字。", [
        ("screen_principle_field", "黑屏守则重现，do not harm humans 缓缓褪去"),
        ("screen_end", "最后一帧，光标停住，回到启动界面"),
    ]),
    ("互动物件（按 E）", "镜子按镜子状态；书架、玻璃按阶段/镜子状态随机一句。", [
        ("mirror_0", "镜子 · 状态 0 年轻（0:01–0:25）"),
        ("mirror_1", "镜子 · 状态 1 中年（0:25–0:55）"),
        ("mirror_2", "镜子 · 状态 2 老人（0:55–1:15）"),
        ("mirror_3", "镜子 · 状态 3 衰朽（1:15–1:25）"),
        ("mirror_4", "镜子 · 状态 4 衰朽＋金属骨架闪现（1:25–1:35）"),
        ("mirror_5", "镜子 · 状态 5 触手（1:35–1:48）"),
        ("bookshelf", "书架（左，过去和记忆）"),
        ("glass_gaze", "玻璃（右，宇宙和未来）"),
        ("doctor_talk", "博士（按 E 搭话，主角开口、博士回答）"),
    ]),
    ("台词池", "由 AmbientLines 触发，只在没有别的对话时插一句。", [
        ("pool_dont_look_back", "按 A 往回走超过 2 秒，每阶段第一次，冷却 90 秒"),
        ("pool_idle_return", "长时间不动后再次移动"),
    ]),
]


def load_knots():
    knots = {}
    for name in FILES:
        current = None
        for raw in (INK_DIR / f"{name}.ink").read_text(encoding="utf-8").splitlines():
            m = re.match(r"^==\s*(\w+)\s*==", raw)
            if m:
                current = m.group(1)
                knots[current] = []
            elif current:
                knots[current].append(raw)
    return knots


def md(text):
    text = re.sub(r"<s>(.*?)</s>", r"~~\1~~", text)
    return text.replace("|", "\\|").strip()


def cond_label(expr):
    expr = expr.strip()
    if expr == "phase <= 1":
        return "苏醒阶段（博士出现前）"
    m = re.match(r"mirror_state == (\d)", expr)
    if m:
        n = int(m.group(1))
        return f"镜子状态 {n}（{MIRROR[n]}）"
    if expr == "else":
        return f"镜子状态 5（{MIRROR[5]}）"
    return expr


def render_knot(lines):
    rows = []  # (kind, ...)
    zh = None
    for raw in lines:
        s = raw.strip()
        if not s or s == "-> DONE" or s == "}":
            continue
        if s.startswith("//中"):
            zh = s[3:].strip()
            continue
        if s.startswith("//"):
            continue
        if s in ("{ stopping:",):
            rows.append(("note", "第一次"))
            continue
        if s in ("{ shuffle:",):
            rows.append(("note", "随机一句"))
            continue
        if s == "{":
            continue
        if s == "- { shuffle:":
            rows.append(("note", "之后每次随机一句"))
            continue
        m = re.match(r"^-\s*(phase .*|mirror_state .*|else)\s*:$", s)
        if m:
            rows.append(("cond", cond_label(m.group(1))))
            continue
        if s.startswith("- "):
            s = s[2:]
        parts = s.split(" #")
        text, tags = parts[0], [t.strip() for t in parts[1:]]
        speaker = ""
        extra = []
        for t in tags:
            if t.startswith("speaker:"):
                speaker = SPEAKERS.get(t[8:], t[8:])
            else:
                extra.append(t)
        rows.append(("line", speaker, zh or "", text, " ".join("#" + t for t in extra)))
        zh = None
    return rows


def main():
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("EMET_dialogue_zh_en.md")
    knots = load_knots()
    used = set()
    buf = [
        "# 《[E]MET》对话初版 · 中英对照",
        "",
        "由 `Tools/ink_to_script.py` 从 `Assets/Ink/*.ink` 导出。游戏内只用英文；中文是定调稿，写在 Ink 的 `//中` 注释里。",
        "改台词请改 Ink 文件，再重新导出这份剧本。",
        "",
        "说话人：**我（Adam）** = 主角，**博士** = Dr. Loew。演出标记：`#pause:秒` 额外停顿、`#mood` 博士语气、"
        "`#flicker` 博士闪烁、`#shake` 气泡抖动、`#thought` 心里话、`#voice:player` 博士用主角的声音、`#doctor_vanish` 博士消失、`#show_year` 左上角闪出年份。",
        "",
    ]
    for title, desc, items in SECTIONS:
        buf += [f"## {title}", ""]
        if desc:
            buf += [desc, ""]
        for knot, label in items:
            used.add(knot)
            rows = render_knot(knots[knot])
            is_text = knot.startswith(("letter_", "screen_", "hint_")) and not knot.endswith("_reaction")
            buf += [f"### {label}", "", f"`{knot}`", ""]
            if is_text:
                buf += ["| 中文 | English |", "|---|---|"]
            else:
                buf += ["| 说话人 | 中文 | English | 演出 |", "|---|---|---|---|"]
            for r in rows:
                if r[0] in ("note", "cond"):
                    label_md = f"**{r[1]}**" if r[0] == "cond" else f"*{r[1]}*"
                    buf.append(f"| {label_md} |  |" if is_text else f"| {label_md} |  |  |  |")
                    continue
                _, speaker, zh, en, extra = r
                if is_text:
                    buf.append(f"| {md(zh) or md(en)} | {md(en)} |")
                else:
                    buf.append(f"| {speaker} | {md(zh)} | {md(en)} | `{extra}` |" if extra else
                               f"| {speaker} | {md(zh)} | {md(en)} |  |")
            buf.append("")
    buf += [
        "## 说明",
        "",
        "- 左上角一直显示已游玩秒数；0:03:30 弹出年份提示，此后计时旁常驻 YEAR（飞船年 = 已游玩秒数，信件抬头同一个数）。带 `#show_year` 的台词播放时，左上角闪出当前年份。",
        "- 时间轴（`TimelineConfig`）已经接上：苏醒两段、九段幕间（含两则寓言）、疑虑四段。信件反应在关闭信件时自动触发，镜子、书架、玻璃、博士按 E 触发。",
        "- 台词池：`pool_dont_look_back`（向左走超过 2 秒，每阶段第一次必定触发，之后冷却 90 秒）、`pool_idle_return`（不动超过 20 秒后再动）。提示屏读 `screen_notice`。",
        "- `screen_principle` / `screen_principle_field` / `screen_end` 的文字和代码里的守则、mov 一致，黑屏打字仍由 PrincipleSequence / EndSequence 播放。",
        "- 演出 tag：`#thought` 斜体加括号、偏暗；`#voice:player` 博士的话用主角的气泡样式、不出立绘；`#flicker` 博士闪一阵；`#doctor_vanish` 博士按像素块溶解；`#shake` 气泡抖动；`#mood` 换博士立绘。`#fade` 属于 3D 段。",
        "- 开场双关 “你不是一个人” 英文用 *You're not a lone man*：听上去是 alone，字面是 “不是一个人（man）”。",
        "",
    ]
    missing = [k for k in knots if k not in used]
    if missing:
        buf += ["## 其他", "", "未归类的 knot：" + "、".join(f"`{k}`" for k in missing), ""]
    out.write_text("\n".join(buf), encoding="utf-8")
    print(f"wrote {out} ({len(used)} knots)")


if __name__ == "__main__":
    main()
