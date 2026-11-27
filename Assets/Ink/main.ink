// [E]MET — Ink 主文件。所有文字（对话、信件、物件独白、台词池）都写在 Ink 里。
// 说话人与演出提示用 tag：#speaker:doctor #mood:sermon #pause:1.5 #shake
// 全局变量由 C# 同步：phase mirror_state letters_read

VAR phase = 0
VAR mirror_state = 0
VAR letters_read = 0

INCLUDE awake.ink
INCLUDE doctor.ink
INCLUDE letters.ink
INCLUDE objects.ink
INCLUDE doubt.ink
INCLUDE pools.ink

-> DONE
