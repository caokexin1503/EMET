// [E]MET — Ink 主文件。所有文字（对话、信件、物件独白、台词池、黑屏文字）都写在 Ink 里。
// 游戏只有英文。每句英文上方的 "//中" 注释是中文定调稿，不进游戏，只给人看；
// Tools/ink_to_script.py 会把它们导出成中英对照剧本。
//
// 说话人与演出提示用行尾 tag：
//   #speaker:player / #speaker:doctor      说话人（主角 Adam / Dr. Loew）
//   #mood:gentle|sermon|fanatic|gloomy     博士语气（对应 DoctorMood）
//   #pause:1.5                             这句之后额外停顿（秒）
//   #shake                                 气泡抖动
//   #flicker                               博士闪烁
//   #voice:player                          博士用主角的声音说话（阶段五）
//   #thought                               主角的心里话（气泡样式不同，不出声）
//   #doctor_vanish                         博士缓缓消失（阶段五）
//   #show_year                             左上角闪出当前飞船年（主角怀疑博士时）
// 全局变量由 C# 同步：phase mirror_state letters_read ship_year
// 台词池、物件独白按 mirror_state 分档（0 年轻 / 1 中年 / 2 老人 / 3 衰朽 / 4 金属骨架闪现 / 5 触手），
// 因为 Voyage 阶段跨了 90 分钟，mirror_state 比 phase 更细。

VAR phase = 0
VAR mirror_state = 0
VAR letters_read = 0
VAR ship_year = 0   // 飞船年 = 已游玩秒数，PlaytimeHUD 读 hint_year 前写入

INCLUDE screens.ink
INCLUDE awake.ink
INCLUDE doctor.ink
INCLUDE letters.ink
INCLUDE objects.ink
INCLUDE doubt.ink
INCLUDE pools.ink

-> DONE
