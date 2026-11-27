// 物件独白：镜子（按 mirror_state）、书架、玻璃。台词按阶段切换。

// 0:01–0:25 年轻人：这就是我。年轻，还很年轻。
== mirror_0 ==
#speaker:player
[TODO] This is me. Young. Still young.
-> DONE

// 0:25–0:55 中年人：我什么时候长出了白发？
== mirror_1 ==
#speaker:player
[TODO] When did I go grey?
-> DONE

// 0:55–1:15 老人：船长也会老。船长也应该老。
== mirror_2 ==
#speaker:player
[TODO] Captains grow old too. Captains ought to.
-> DONE

// 1:15–1:25 衰朽：……我还能走多久？
== mirror_3 ==
#speaker:player
[TODO] ...How much longer can I walk?
-> DONE

// 1:25–1:35 衰朽，闪过一帧金属骨架：刚才那是什么？
== mirror_4 ==
#speaker:player
[TODO] What was that just now?
-> DONE

// 1:35–1:48 触手：不说话，只有呼吸声
== mirror_5 ==
#pause:3
-> DONE

== bookshelf ==
#speaker:player
{ phase:
- 1: [TODO] Bookshelf line (awake).
- else: [TODO] Bookshelf line.
}
-> DONE

== glass_gaze ==
#speaker:player
[TODO] Gazing at the stars.
-> DONE
