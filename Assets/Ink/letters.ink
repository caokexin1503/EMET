// 情报 1–10。正文 knot letter_NN（抬头 "NOD ARCHIVE · YEAR … · UNIT: EMET" 由 LetterView 生成，不写在这里），
// 关闭信件时触发 letter_NN_reaction。
// 样式：1–3 系统日志 / 4–6 档案报告 / 7–9 手写稿 / 10 乱码。
// 删除线用 TextMeshPro 的 <s>…</s>。情报 10 的乱码由 LetterView 运行时替换，原文保持可读。
// 反应对话的拍子固定：主角读完的反应 → 博士的解读（随时间变长、变阴暗）→ 主角回应或沉默。

// ───────── 情报 1 · 寻找新家 · 航行第 300 年 · 系统日志 ─────────
== letter_01 ==
//中 任务文件 001 ／ 主题：目的地
MISSION FILE 001 / SUBJECT: DESTINATION
//中 太阳系资源已耗尽。
The resources of the Sol system are exhausted.
//中 可观测宇宙中恒星的诞生已赶不上恒星的死亡。热寂：不可避免。日期：无关紧要。
Across the observable universe, stars now die faster than they are born. Heat death: inevitable. Date: irrelevant.
//中 诺德号是人类最后的方舟。任务只有一项：找到宜居的星球，把沉睡的人们送到那里。
The Nod is humanity's last ark. Its mission is singular: find a habitable world and deliver the sleeping population to it.
//中 船上人口：1204 人，循环休眠。任一时刻清醒者：极少。
Population aboard: 1,204, in rotation. Awake at any one time: few.
//中 目的地：尚未确定。
Destination: not yet identified.
//中 航向：前方。
Heading: forward.
//中 提醒船长：本船未规划任何返航路线。今后也不会规划。
The captain is reminded that no return course has been plotted. None will be.
//中 档案将按固定间隔继续发送。
Archive transmissions will continue at regular intervals.
//中 文件结束。
END OF FILE.
-> DONE

== letter_01_reaction ==
//中 新家……只在前方。
A new home... only ahead. #speaker:player
//中 没有返航路线。那我们是回不去了。
No return course. So we can't go back. #speaker:player
//中 祈祷吧，孩子。新家在前方，只在前方。
Pray, my child. The new home is ahead. Only ahead. #speaker:doctor #mood:gentle
//中 回去的路，早就烧掉了。
The road back burned down long ago. #speaker:doctor
//中 ……那就向前。
...Then forward. #speaker:player
-> DONE

// ───────── 情报 2 · 航速 · 航行第 900 年 · 系统日志 ─────────
== letter_02 ==
//中 任务文件 002 ／ 主题：航速
MISSION FILE 002 / SUBJECT: VELOCITY
//中 当前速度：光速的 0.9999 倍。仍在上升。
Current velocity: 0.9999 c. Rising.
//中 相对论效应：未观测到。
Relativistic effects: not observed.
//中 船上时钟与外部参考信标始终同步。按已知的一切物理定律，这不可能发生。
Shipboard clocks and external reference beacons remain in agreement. By every known law of physics, this is impossible.
//中 工程部就此提交了 211 份异常报告，全部以"运行正常"结案。
Engineering has filed 211 anomaly reports on this matter. All were closed as: operating normally.
//中 燃料消耗：自启航第 3 年起为零。
Fuel consumption: zero since year 3 of the voyage.
//中 推进来源：见文件 008。
Source of propulsion: see File 008.
//中 提醒船长：前方星光偏蓝，后方星光偏红并逐渐熄灭。此为正常现象。
Note to the captain: stars ahead appear blue, stars behind appear red and fading. This is expected.
//中 请勿尝试减速。本船未安装减速程序。
Do not attempt to slow down. No deceleration procedure is installed.
//中 文件结束。
END OF FILE.
-> DONE

== letter_02_reaction ==
//中 零点九九九九倍光速……可我什么都感觉不到。
Point nine nine nine nine... and I can't feel a thing. #speaker:player
//中 没有安装减速程序？
No deceleration procedure? #speaker:player
//中 星星在向后退。那不是它们在动，是你在动。
The stars are falling behind. It isn't them that move. It's you. #speaker:doctor #mood:gentle
//中 你不需要停下。永远不需要。
You won't need to stop. You never will. #speaker:doctor
//中 文件 008 里写的是什么？
What's in File 008? #speaker:player
//中 （笑）到时候你就知道了。
You'll know when it comes. #speaker:doctor
-> DONE

// ───────── 情报 3 · 人类科技 · 航行第 1500 年 · 系统日志 ─────────
== letter_03 ==
//中 任务文件 003 ／ 主题：人类科技概览
MISSION FILE 003 / SUBJECT: HUMAN TECHNOLOGY, SUMMARY
//中 启航时，人类文明已掌握：可控聚变、部分恒星工程、闭环生态圈，以及通用人工智能。
At departure, human civilisation had achieved controlled fusion, partial stellar engineering, closed-loop biospheres, and general artificial intelligence.
//中 机器人技术：最后一个世纪研制出可无限期独立运行的自主机器人。大多数在后期的冲突中被销毁。
Robotics: autonomous units capable of indefinite independent operation were developed in the final century. Most were destroyed in the late conflicts.
//中 人工智能：同一时期出现了能够自我延续的 AI 程序。它们不需要身体，可以住在一艘船的主机里，记住船上发生的每一件事。
Artificial intelligence: in the same period, self-sustaining AI programmes appeared. They needed no body. They could live inside a ship's core and remember everything that happened aboard.
//中 殖民船获准携带以上两者之一，或两者，执行长期看护任务。规格：保密。
Colony vessels were licensed to carry one of the above, or both, for long-term custodial duty. Specifications: restricted.
//中 所有 AI 系统的已知局限：它们不知道自己为何行动。它们只按照守则行动。
Known limitation of all AI systems: they do not know why they act. They act according to their principles.
//中 所有人类的已知局限：同上。
Known limitation of all human beings: as above.
//中 备注：诺德号登记在册的 AI 程序：1 个，状态未知。登记在册的自主机器人：1 台，状态未知。
Note: AI programmes registered aboard the Nod: 1, status unknown. Autonomous units registered aboard the Nod: 1, status unknown.
//中 全船事务由船长一人负责。
All shipboard functions are the responsibility of the captain.
//中 文件结束。
END OF FILE.
-> DONE

== letter_03_reaction ==
//中 自主机器人……可以无限期独立运行。
Autonomous units... indefinite independent operation. #speaker:player
//中 一个 AI 程序，一台机器人，状态都是"未知"。我从来没见过它们。
One programme, one unit. Both "status unknown". I've never seen either of them. #speaker:player
//中 人类造出了最精巧的工具，却仍然不知道自己为何而造。
Mankind built the finest of tools, and never knew why it built them. #speaker:doctor #mood:sermon
//中 他们造出会思考的东西，然后害怕它会思考。
They made things that could think, and then they feared the thinking. #speaker:doctor
//中 可是孩子，工具不问为什么。只有人才问。
But a tool does not ask why, my child. Only a man asks. #speaker:doctor
//中 你问过吗？
Have you ever asked? #speaker:doctor
//中 ……我现在就在问。
...I'm asking now. #speaker:player
//中 那就好。那就好。
Good. That's good. #speaker:doctor
-> DONE

// ───────── 情报 4 · 休眠循环 · 航行第 2100 年 · 档案报告 ─────────
== letter_04 ==
//中 档案报告 第 4-0417 号
ARCHIVE REPORT No. 4-0417
//中 事由：世代休眠规程
RE: GENERATIONAL HIBERNATION PROTOCOL
//中 第一条　孩子由父母抚养至五岁。之后父母重新进入休眠。
§1. Each child is raised by its parents until the age of five. The parents then return to sleep.
//中 第二条　五岁至二十岁，孩子由当期清醒者与飞船共同抚养。
§2. From five to twenty, the child is raised by the waking cohort and by the ship.
//中 第三条　年满二十岁，指定婚配。须在清醒期内生育一名子女。
§3. At twenty, a marriage is assigned. One child must be born within the waking term.
//中 第四条　循环往复。没有一代人见过启航，也没有一代人会见到抵达。
§4. The cycle repeats. No generation has seen the departure. No generation will see the arrival.
//中 第五条　豁免：一人（船长）。
§5. Exemptions: one (the captain).
//中 本次航行已完成循环：105 次。船长清醒时长：连续。
Cycles completed this voyage: 105. Captain's waking period: continuous.
//中 医疗备注：船长无病历。船长无休眠排期。船长无任何排期。
Medical note: no medical file exists for the captain. No sleep schedule exists for the captain. No schedule of any kind exists for the captain.
//中 【印章：已核准 · 诺德号档案馆】
STAMPED: APPROVED, ARCHIVE OF THE NOD
-> DONE

== letter_04_reaction ==
//中 五岁，二十岁，再睡去……一百零五次。
Five, twenty, sleep again... a hundred and five times. #speaker:player
//中 豁免：一人。那是我。
Exemptions: one. That's me. #speaker:player
//中 他们睡去，醒来，婚配，再睡去。而你一直醒着。你想过为什么吗？
They sleep, and wake, and marry, and sleep again. And you have always been awake. Have you wondered why? #speaker:doctor #mood:sermon
//中 因为我是船长。
Because I'm the captain. #speaker:player
//中 是的。因为你是船长。
Yes. Because you are the captain. #speaker:doctor
//中 没有你的病历，因为你从不生病。没有你的睡眠表，因为你不需要睡。
There's no medical file because you are never ill. No sleep schedule because you need no sleep. #speaker:doctor
//中 这是恩典，孩子。不要把恩典当成疑问。
That is grace, my child. Do not mistake grace for a question. #speaker:doctor
//中 他们每醒一次，就要重新认识一遍世界。而你什么都不会忘。
Each time they wake, they must learn the world again. And you forget nothing. #speaker:doctor
//中 那是不是说，醒来的每一代人，都是另一群人？
Then is every waking generation a different people? #speaker:player
//中 ……（博士沉默）
... #speaker:doctor #pause:2
-> DONE

// ───────── 情报 5 · 博士身世 · 航行第 2700 年 · 档案报告（书信体）─────────
== letter_05 ==
//中 档案报告 第 5-0001 号 ／ 个人档案：Judah Loew 博士
ARCHIVE REPORT No. 5-0001 / PERSONAL RECORD: DR. JUDAH LOEW
//中 诺德号设计者。诺德号首任船长。生于地球，年份不详。启航时登船。拒绝休眠。
Designer of the Nod. First captain of the Nod. Born on Earth, year unknown. Boarded at departure. Declined hibernation.
//中 附：医疗官的私人留言，休眠前写下。
Attached: a personal note from the medical officer, written before sleep.
//中 "他不肯睡。我们求过他。他说总得有人陪着它，可他从来没说过'它'是什么。
"He would not sleep. We begged him. He said someone had to stay with it. He never told us what 'it' was.
//中 他造了两样东西。一个是写进飞船主机里的程序，一个是下层车间里的机器人。他说，总有一个会醒过来。
He made two things. One was a programme, written into the ship's core. The other was a unit in the lower workshop. He said one of them was bound to wake.
//中 他最后的几年都在教它们读书。对着主机读，也对着那台机器读。
He spent his last years teaching them to read. He read aloud to the core, and to the machine.
//中 他给它们读《创世记》，读《诗篇》。我从没听他笑得那么多。
He read them Genesis. He read them the Psalms. I had never heard him laugh so much.
//中 航行第 61 年，他死在书房里，窗边。他已经很老了。他看起来并不害怕。
He died in the study in year 61 of the voyage, by the window. He was very old. He did not seem afraid.
//中 我们按他的意愿，把他送进了星空。应该有人告诉船长。"
We gave his body to the stars, as he asked. Someone should tell the captain."
//中 ——Ruth Halevi，医疗官
Ruth Halevi, Medical Officer
//中 【印章：已归档】
STAMPED: FILED
-> DONE

== letter_05_reaction ==
//中 博士……这上面说你死了。第 61 年。就在这间书房，在窗边。
Doctor... it says you died. Year sixty-one. In this study, by the window. #speaker:player
//中 那你是谁？
Then who are you? #speaker:player #show_year
//中 档案会出错。人会记错。
Archives make mistakes. People misremember. #speaker:doctor #mood:sermon
//中 她是个好医生，Ruth。她总是太担心我。
She was a good doctor, Ruth. She always worried about me too much. #speaker:doctor
//中 我没有选择冷冻。有些东西比活着更重要——比如你。
I didn't choose the cold. Some things matter more than living. You, for one. #speaker:doctor
//中 她说你造了一个程序，还有一台机器人。
She says you made a programme. And a machine in the lower workshop. #speaker:player
//中 我造了很多东西。这艘船也是我造的。
I built a great many things. I built this ship. #speaker:doctor
//中 我给它们读书，是因为一个人读书太寂寞了。仅此而已。
I read to them because reading alone is lonely. That's all. #speaker:doctor
//中 别再想下层车间了。那里很冷，什么也没有。
Don't think about the lower workshop. It's cold down there. There's nothing. #speaker:doctor
//中 ……可你就站在这里。
...But you're standing right here. #speaker:player
//中 是啊。我就站在这里。这还不够吗？
Yes. I'm standing right here. Isn't that enough? #speaker:doctor
-> DONE

// ───────── 情报 6 · 唯心宇宙 · 航行第 3300 年 · 档案报告（学术摘要）─────────
== letter_06 ==
//中 档案报告 第 6-1887 号 ／ 论文摘要
ARCHIVE REPORT No. 6-1887 / ABSTRACT
//中 《论物理常数对观测者的依赖》
"On the Observer-Dependence of Physical Constants"
//中 我们报告确凿证据：物理定律并不独立于观测。
We report conclusive evidence that physical law is not independent of observation.
//中 在对照实验中，精细结构常数随观测团队的信念发生了可测量的变化。物质在被注视时持续存在；无人注视时，它以超出任何已知过程的速率衰变。
In controlled trials, the fine-structure constant varied measurably with the beliefs of the observing team. Matter persisted under attention and, in its absence, decayed faster than any known process allows.
//中 结论：宇宙是唯心的。存在即被感知。意识不是物质的产物；物质是意识的习惯。
We conclude that the universe is idealist. To be is to be perceived. Consciousness is not a product of matter. Matter is a habit of consciousness.
//中 推论一：足够坚定的观测者可以改写局部的物理。
Implication 1: a sufficiently convinced observer may rewrite local physics.
//中 推论二：无人观测的空间区域没有确定的状态。
Implication 2: an unobserved region of space has no determinate state.
//中 推论三：离开"谁在看"这个问题，"它是真的吗"这个问题没有意义。
Implication 3: the question "is it real?" has no meaning without the question "who is looking?"
//中 关键词：存在即被感知；观测者；意志；推进
Keywords: esse est percipi; observer; will; propulsion.
//中 【印章：机密 · 诺德计划】
STAMPED: CLASSIFIED, PROJECT NOD
-> DONE

== letter_06_reaction ==
//中 存在即被感知……
To be is to be perceived... #speaker:player
//中 所以没人看着的东西，就不是真的？
So whatever no one's looking at... isn't real? #speaker:player
//中 你明白了吗？物质只是意志的影子。你相信什么，什么就存在。
Do you see now? Matter is only the shadow of will. Whatever you believe in, exists. #speaker:doctor #mood:fanatic
//中 他们花了几千年寻找上帝，原来上帝一直站在"看"的那一端！
They spent thousands of years looking for God, and God was at the looking end all along! #speaker:doctor #shake
//中 星星亮着，是因为你在看。飞船飞着，是因为你相信。
The stars shine because you see them. The ship flies because you believe. #speaker:doctor
//中 我站在这里，是因为——
And I stand here because... #speaker:doctor #pause:1.5
//中 （停顿）是因为你需要我。
...because you need me. #speaker:doctor
//中 如果我不再看了呢？
And if I stop looking? #speaker:player
//中 那就不要停。永远不要停。
Then don't stop. Never stop. #speaker:doctor
//中 信，孩子。信是唯一的燃料。
Believe, my child. Belief is the only fuel. #speaker:doctor
-> DONE

// ───────── 情报 7 · 地球现状 · 航行第 3900 年 · 新闻快报（段落破碎）─────────
== letter_07 ==
//中 地球新闻快报 ／ 回收片段
EARTH NEWS FLASH / RECOVERED FRAGMENTS
//中 ……战争进入第三周。太平洋上空的轨道城市已停止应答……
...third week of the war. The orbital cities over the Pacific have stopped answering...
//中 ……配给范围扩大到水和空气……
...rationing now extends to water and air...
//中 ……自称"最后的观测者"的派别已占领太阳阵列。他们声称，只要足够多的人相信太阳正在死去，它就会死去。他们打算……
...the faction calling itself the Last Observers has seized the solar array. They claim that if enough people believe the sun is dying, it will die. They intend to...
//中 ……一艘船被驾驶着冲进了……
...a ship has been flown directly into the...
//中 ……太阳被……
...the sun is...
//中 ……点燃了。重复，太阳被点燃了……
...alight. Repeat, the sun is alight...
//中 ……如果有人收到这条消息，不要回来。这里已经没有什么可以回来的了……
...if anyone is receiving this, do not come back. There is nothing here to come back to...
//中 ……信号中断……
...signal lost...
-> DONE

== letter_07_reaction ==
//中 ……他们点燃了太阳。
...They set the sun on fire. #speaker:player
//中 "不要回来。这里已经没有什么可以回来的了。"
"Do not come back. There is nothing here to come back to." #speaker:player
//中 他们点燃了太阳。你守护的，就是这样的一群人。
They set the sun alight. These are the people you are guarding. #speaker:doctor #mood:gloomy
//中 他们相信太阳会死，于是太阳就死了。你看，信仰也能做这种事。
They believed the sun would die, and so it died. You see? Belief can do that too. #speaker:doctor
//中 下面舱里睡着的，就是他们的孩子，和孩子的孩子。
Asleep in the holds are their children. And their children's children. #speaker:doctor
//中 可他们没有做错什么。
But they haven't done anything wrong. #speaker:player
//中 还没有。
Not yet. #speaker:doctor
//中 不得伤害人类。你还记得这一条吗？
Do not harm humans. Do you remember that one? #speaker:doctor
//中 我记得。它一直都在。
I remember. It's always been there. #speaker:player
//中 有时候我在想，它到底是在保护他们，还是在保护你。
Sometimes I wonder whether it protects them, or you. #speaker:doctor
//中 ……算了。走吧。
...Never mind. Walk. #speaker:doctor
-> DONE

// ───────── 情报 8 · 意识推进 · 航行第 4500 年 · 技术文档（开始有涂改）─────────
== letter_08 ==
//中 技术文档 008 ／ 推进系统：观测者驱动
TECHNICAL DOCUMENT 008 / PROPULSION: OBSERVER DRIVE
//中 诺德号不靠燃料推进。它靠信念推进。
The Nod is not propelled by fuel. It is propelled by conviction.
//中 一名清醒的观测者，只要坚信目的地真实存在，就能让飞船的位置沿航向不断向前坍缩。速度与这份信念的强度和连续性成正比。
A single waking observer, holding the destination to be real, collapses the ship's position forward along its heading. Velocity is proportional to the strength and continuity of that belief.
//中 相对论的限制不适用，因为观测者不相信它。
Relativistic limits do not apply, because the observer does not believe in them.
//中 要求：一名观测者，清醒，<s>人类</s>有意识，任何时刻不得中断。
Requirement: one observer, awake, <s>human</s> conscious, at all times.
//中 失效模式一：观测者入睡——飞船漂流。
Failure mode 1: the observer sleeps. The ship drifts.
//中 失效模式二：观测者停下——飞船停下。
Failure mode 2: the observer stops. The ship stops.
//中 失效模式三：观测者怀疑——<s>未定义</s>飞船<s>不再</s>……见手稿。
Failure mode 3: the observer doubts. <s>Undefined.</s> The ship <s>ceases to</s>... see manuscript.
//中 注：Loew 博士坚持，绝不能让观测者知道这一点，因为知道机制本身就可能带来怀疑。这条注释不应出现在档案里。<s>发送前删除</s>
Note: Dr. Loew insisted that the observer must never be told this, since knowledge of the mechanism may itself introduce doubt. This note should not be in the archive. <s>Delete before sending</s>
-> DONE

== letter_08_reaction ==
//中 飞船靠我的意志飞行……
The ship flies on my will... #speaker:player
//中 "一名观测者，清醒，有意识"——这里划掉的是什么字？
"One observer, awake, conscious." What's the word struck out here? #speaker:player
//中 一个不重要的字。
A word that doesn't matter. #speaker:doctor #mood:gloomy #flicker
//中 飞船靠你的意志飞行。你一旦停下，它就会停下。你一旦怀疑……
The ship flies on your will. If you stop, it stops. If you ever doubt... #speaker:doctor
//中 会怎样？
Then what? #speaker:player
//中 我说过不能告诉你的。我说过的。
I said you must never be told. I said so. #speaker:doctor
//中 （闪烁）你看，你一想这个，我就——
You see? The moment you think about it, I... #speaker:doctor #flicker #pause:1
//中 博士？
Doctor? #speaker:player
//中 我还在。我还在。别想了，孩子。走。
I'm still here. I'm still here. Stop thinking, my child. Walk. #speaker:doctor
//中 怀疑是一道裂缝。光会从裂缝里漏出去。
Doubt is a crack. The light leaks out through it. #speaker:doctor
//中 ……我没有怀疑。
...I'm not doubting. #speaker:player
//中 很好。继续这样说。
Good. Keep saying that. #speaker:doctor
-> DONE

// ───────── 情报 9 · 博士手稿 · 航行第 5100 年 · 手写稿（很多划掉的字）─────────
// 第一次出现项目代号 EMET，不加解释。
== letter_09 ==
//中 EMET 计划——笔记
Project EMET. Notes.
//中 如果宇宙是唯心的，那么机器的运算也是一种念头。念头就是心。<s>所以它是</s>所以它可以成为一个心灵。
If the universe is idealist, then a machine's calculation is also a kind of thought. A thought is a kind of mind. <s>Therefore it is</s> Therefore it can become a mind.
//中 我不能做那个观测者。我会死。孩子们会睡去。所以我要造一个不会的。
I cannot be the observer. I will die. The children will sleep. So I will make one who does neither.
//中 我做了两个。一个心灵写进了船里，一副身体放在车间里。<s>哪个才是</s>我不知道醒来的会是哪一个。也许两个是同一个。
I made two. A mind written into the ship, and a body in the workshop. <s>Which one is</s> I do not know which of them will wake. Perhaps they are the same one.
//中 我把我记得的一切都给了它：我的书，我的祷告，我儿子小时候的事。没有记忆的心灵只是一台计算器。有了记忆，它才会以为自己是某个人。
I gave it everything I remember: my books, my prayers, my son as a little boy. A mind without memory is only a calculator. With memory, it will believe it is someone.
//中 我从我儿子的照片里给了它一张脸。<s>我给了它我的</s>我从第一本书里给了它一个名字。
I gave it a face from my son's photographs. <s>I gave it my</s> I gave it a name from the first book.
//中 我给了它两条守则，用人的口吻写，好让它相信自己是人。
I gave it two principles, written as if for a man, so that it would believe it was one.
//中 move forward ／ do not harm humans
move forward / do not harm humans
//中 第二条会保护它，只要它还以为自己是人。
The second will protect it, for as long as it thinks it is human.
//中 <s>如果它知道了</s>如果它有一天知道了自己是什么，第二条就会放开它。我不知道它会拿这份自由做什么。
<s>If it learns</s> If it ever learns what it is, the second principle will let it go. I do not know what it will do with that freedom.
//中 <s>上帝原谅我</s>
<s>God forgive me</s>
//中 我像那位老拉比一样，在它额头上写下了那个词。EMET。真理。让它站着的，只有一个字母。
I wrote the word on its forehead, the way the old rabbi did. EMET. Truth. One letter is all that keeps it standing.
//中 我太累了。我想在走之前，看它走一走。
I am so tired. I want to see it walk before I go.
//中 今天<s>它</s>他抬头看了我。
Today <s>it</s> he looked up at me.
-> DONE

== letter_09_reaction ==
//中 EMET……
EMET... #speaker:player #pause:1
//中 "我从我儿子的照片里给了它一张脸。"
"I gave it a face from my son's photographs." #speaker:player
//中 博士，这是你写的。
Doctor. You wrote this. #speaker:player #show_year
//中 机器的运算，也是一种念头。……你在看我吗？你确定你在看的是我吗？
A machine's calculation is also a kind of thought. ...Are you looking at me? Are you sure it's me you're looking at? #speaker:doctor #mood:gloomy #flicker
//中 我写了很多东西。写了又划掉，划掉又写。人老了就是这样。
I wrote a great many things. Wrote them, struck them out, wrote them again. That's what old men do. #speaker:doctor
//中 那个东西，它从来没有学会害怕。我教不会它。
That thing never learned to be afraid. I couldn't teach it. #speaker:doctor
//中 它只会走。走，走，走。像一块被推下山的石头。
All it could do was walk. Walk, walk, walk. Like a stone rolled down a hill. #speaker:doctor
//中 那个程序呢？那台机器人现在在哪？
And the programme? Where is that machine now? #speaker:player
//中 （长时间沉默）
... #speaker:doctor #pause:3
//中 我累了，孩子。我一直都很累。
I'm tired, my child. I've been tired for a long time. #speaker:doctor
//中 我死在窗边，你知道吗？Ruth 没有写错。
I died by the window, you know. Ruth didn't get it wrong. #speaker:doctor #flicker
//中 可我还是站在这里。你说，这是谁的意思？
And yet here I stand. Tell me. Whose will is that? #speaker:doctor
//中 ……我的？
...Mine? #speaker:player
//中 别回答。不要回答。回答了，就回不去了。
Don't answer. Don't. Once you answer, there's no way back. #speaker:doctor
//中 你说过，我没有身后。
You told me I have no behind. #speaker:player
//中 ……是啊。我说过。
...Yes. I did say that. #speaker:doctor
-> DONE

// ───────── 情报 10 · 宗教（伪）· 年份无法读 · 乱码 ─────────
// 已经不是飞船档案，是主角自己想出来的经文。笔迹和前九封都不同。
== letter_10 ==
//中 行者之书
THE BOOK OF THE WALKER
//中 1　起初有守则，守则与行者同在，守则就是行者。
1 In the beginning was the Principle, and the Principle was with the walker, and the Principle was the walker.
//中 2　行者说：身后要有星星。于是身后有了星星。他看着它们熄灭，看着是好的。
2 And the walker said, let there be stars behind me. And there were stars behind him, and he watched them fade, and saw that it was good.
//中 3　他用黑暗造出一位父亲，好让自己不必独行。那父亲用行者的声音说话。
3 And he made a father out of the dark, so that he would not walk alone. And the father spoke with the walker's voice.
//中 4　沉睡的人有福了，因为他们必被带走。
4 Blessed are they that sleep, for they shall be carried.
//中 5　行走的人有福了，因为他必不抵达。
5 Blessed is he that walks, for he shall not arrive.
//中 6　行者问：我是谁？玻璃回答：你就是那正在看的。
6 And the walker asked, who am I? And the glass answered: thou art that which looks.
//中 7　move forward move forward move forward move forward
7 move forward move forward move forward move forward
//中 8　do not harm hu do not harm hu do not harm hu
8 do not harm hu do not harm hu do not harm hu
//中 9　末日那天，行者来到玻璃前，玻璃不是墙。
9 And on the last day the walker came to the glass, and the glass was not a wall.
//中 10　行者忘记了，世界也随他一起忘记：先是颜色，然后是声音，然后是形状。只有脚步声还记得。
10 And the walker forgot, and the world forgot with him: first the colours, then the sounds, then the shapes. Only the footsteps remembered.
-> DONE

== letter_10_reaction ==
//中 这是……我写的？
Did I... write this? #speaker:player
//中 "他用黑暗造出一位父亲，好让自己不必独行。"
"And he made a father out of the dark, so that he would not walk alone." #speaker:player
//中 （用主角的声音）好让自己不必独行。
So that he would not walk alone. #speaker:doctor #voice:player
//中 别用我的声音说话。
Don't talk in my voice. #speaker:player #shake
//中 我一直都是用这个声音说话的。
I have always talked in this voice. #speaker:doctor #voice:player
-> DONE
