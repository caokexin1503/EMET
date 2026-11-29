// 黑屏与提示屏上的文字。不是对话气泡：由启动流程 / 3D 结尾逐字打出（等宽字体）。
// 目前 BootFlow 里还有一份硬编码的提示文字，接入后以这里为准。

// 阶段一：点击开始后、进入黑屏守则之前的提示屏。
== screen_notice ==
//中 这段旅程大约需要两个小时。
This journey takes about two hours.
//中 它无法暂停，也无法存档。
It cannot be paused or saved.
//中 内容提示：本作涉及自杀主题。
Content note: this story deals with suicide.
-> DONE

// 阶段二 0:03:30：左上角计时下方的提示，之后计时旁常驻 YEAR。飞船年 = 已游玩秒数。
== hint_year ==
//中 已经过去 {ship_year} 秒。
{ship_year} seconds have passed.
//中 在外面，诺德号已经航行了 {ship_year} 年。
Out there, the Nod has sailed for {ship_year} years.
-> DONE

// 阶段一：黑屏，逐字打出守则，光标闪烁，停留两秒后画面亮起。
== screen_principle ==
principle:
  move forward
  do not harm humans
-> DONE

// 阶段六开头：守则重现，"do not harm humans" 缓缓褪去，只剩 "move forward"。
// 褪去由演出完成，这里只给原文；第二行带 #fade 标记。
== screen_principle_field ==
principle:
  move forward
  do not harm humans #fade
-> DONE

// 阶段六最后一帧：脚步声停下，全黑，打出 mov，光标停住。没有 The End。
== screen_end ==
mov
-> DONE
