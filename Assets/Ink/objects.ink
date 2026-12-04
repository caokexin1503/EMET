// Object monologues: mirror (by mirror_state), bookshelf, glass. All spoken by the protagonist.
// Mirror: the first time each state is opened plays the sample line, then random.
// Bookshelf: on the left, the past and memory. Later on, the words in the books turn into the repeated rules.
// Glass: on the right, the universe and the future. In Phase 5 it is where he walks in.

// ───────── Mirror ─────────

// 0:01–0:25 young
== mirror_0 ==
{ stopping:
    //中 这就是我。年轻，还很年轻。
    - This is me. Young. Still young. #speaker:player
    - { shuffle:
        //中 那是我的眼睛。我想是吧。
        - Those are my eyes. I think. #speaker:player
        //中 我笑一下，他也笑一下。很好。
        - I smile, and he smiles. Good. #speaker:player
        //中 一张船长的脸。还算可靠。
        - A captain's face. Reliable enough. #speaker:player
      }
}
-> DONE

// 0:25–0:55 middle-aged
== mirror_1 ==
{ stopping:
    //中 我什么时候长出了白发？
    - When did I go grey? #speaker:player
    - { shuffle:
        //中 我不记得这些皱纹是哪一年来的。
        - I don't remember which year these lines arrived. #speaker:player
        //中 时间在镜子里走得比在我身上快。
        - Time moves faster in the mirror than it does in me. #speaker:player
        //中 至少我还认得他。
        - At least I still recognise him. #speaker:player
        //中 我记得这张脸年轻的样子。还记得，就说明我还是他吗？
        - I remember this face when it was young. If I still remember, does that mean I'm still him? #speaker:player
      }
}
-> DONE

// 0:55–1:15 old
== mirror_2 ==
{ stopping:
    //中 船长也会老。船长也应该老。
    - Captains grow old too. Captains ought to. #speaker:player
    - { shuffle:
        //中 他的手在抖。我的手没有。
        - His hands are shaking. Mine aren't. #speaker:player
        //中 老人都会这样盯着镜子看吗？
        - Do all old men stare into mirrors like this? #speaker:player
        //中 我应该老了。我应该。
        - I'm supposed to be old. I'm supposed to. #speaker:player
      }
}
-> DONE

// 1:15–1:25 decaying
== mirror_3 ==
{ stopping:
    //中 ……我还能走多久？
    - ...How much longer can I walk? #speaker:player
    - { shuffle:
        //中 这张脸在剥落。
        - This face is coming apart. #speaker:player
        //中 我的腿不疼。为什么镜子里的人看起来那么疼？
        - My legs don't hurt. So why does he look like his do? #speaker:player
        //中 再走一会儿。再走一会儿就好。
        - A little further. Just a little further. #speaker:player
      }
}
-> DONE

// 1:25–1:35 decaying (skull flash temporarily off, PhilC 2026-12-04; lines changed to speak only of aging and strangeness)
== mirror_4 ==
{ stopping:
    //中 那还是我吗？
    - Is that still me? #speaker:player #shake
    - { shuffle:
        //中 我认不出这双眼睛了。
        - I don't recognise these eyes anymore. #speaker:player
        //中 我眨眼，他晚一点才眨。
        - I blink. He blinks a moment later. #speaker:player
        //中 别再看了。
        - Stop looking. #speaker:player
      }
}
-> DONE

// 1:35–1:48 decaying (tentacles temporarily off). No words, only breathing.
== mirror_5 ==
//中 （不说话，只有呼吸声）
... #speaker:player #pause:3
-> DONE

// ───────── Bookshelf ─────────

== bookshelf ==
{
- phase <= 1:
    { shuffle:
        //中 《创世记》。书脊都磨白了。
        - Genesis. The spine is worn white. #speaker:player
        //中 一本星图。最后一页是空白的。
        - A star atlas. The last page is blank. #speaker:player
        //中 博士的笔记本。字太小了，我看不清。
        - Dr. Loew's notebook. His writing is too small to read. #speaker:player
        //中 《布拉格传说》。书签夹在泥人那一章。
        - Tales of Prague. The bookmark is in the chapter about the clay man. #speaker:player
        //中 一本飞船操作手册。我一页都没读过，却全都知道。
        - A ship's manual. I've never read a page of it, and yet I know it all. #speaker:player
    }
- mirror_state == 0:
    { shuffle:
        //中 《诗篇》。有一行划了线："我未成形的体质，你的眼早已看见。"
        - Psalms. One line is underlined: "Thine eyes did see my substance, yet being unperfect." #speaker:player
        //中 一本儿童读物：《小船长》。
        - A children's book. The Little Captain. #speaker:player
        //中 一本航海日志。第一页只写了一个词：向前。
        - A logbook. The first page says only one word: forward. #speaker:player
        //中 博士的日记："今天它第一次站起来了。"
        - The Doctor's diary: "Today it stood up for the first time." #speaker:player
    }
- mirror_state == 1:
    { shuffle:
        //中 日记碎片："我把我能给的都给了它：一张脸，一个名字，一个目标。"
        - A diary fragment: "I gave it what I could. A face. A name. A purpose." #speaker:player
        //中 一篇关于冷冻休眠的论文。页边写满了"不"。
        - A paper on cryosleep. The margins are full of the word "no". #speaker:player
        //中 《西西弗斯神话》。谁会把这种书带上方舟？
        - The Myth of Sisyphus. Who brings a book like that onto an ark? #speaker:player
        //中 博士的日记："它问我为什么要向前。我说：因为后面什么都没有。"
        - The Doctor's diary: "It asked me why forward. I told it: because there is nothing behind." #speaker:player
    }
- mirror_state == 2:
    { shuffle:
        //中 书页受潮了。字在往下流。
        - The pages are damp. The words are running down. #speaker:player
        //中 日记："他们说我该睡了。我说我想再看它一会儿。"
        - The diary: "They say I should sleep. I told them I want to watch it a little longer." #speaker:player
        //中 一本没有书名的书。每一页都只写着同一句：存在即被感知。
        - A book with no title. Every page says the same thing: to be is to be perceived. #speaker:player
    }
- mirror_state == 3:
    { shuffle:
        //中 日记最后一页："我不怕死。我怕它停下。"
        - The last page of the diary: "I am not afraid to die. I am afraid it will stop." #speaker:player
        //中 一本相册。照片里的男孩长得像我。可我不记得我有过童年。
        - A photo album. The boy in the pictures looks like me. But I don't remember having a childhood. #speaker:player
        //中 这本我读过。这本也读过。我读过它们多少遍了？
        - I've read this one. And this one. How many times have I read them? #speaker:player
        //中 墨迹很淡，像被人一遍一遍擦过。
        - The ink is faint, as if someone wiped it away again and again. #speaker:player
    }
- mirror_state == 4:
    { shuffle:
        //中 整页都是：move forward。move forward。move forward。
        - move forward. move forward. move forward. move forward. #speaker:player
        //中 do not harm humans。do not harm humans。do not harm hu——
        - do not harm humans. do not harm humans. do not harm hu... #speaker:player
        //中 每一本书都写着同一句话。是我写的吗？
        - Every book says the same thing. Did I write them? #speaker:player
    }
- else:
    { shuffle:
        //中 move forward move forward move forward move forward move forward
        - move forward move forward move forward move forward move forward #speaker:player
        //中 书是空的。
        - The books are empty. #speaker:player
    }
}
-> DONE

// ───────── Glass ─────────

== glass_gaze ==
{
- phase <= 1:
    { shuffle:
        //中 星星在流动。真美。
        - The stars are flowing. Beautiful. #speaker:player
        //中 外面那么黑，里面那么亮。
        - So dark out there. So bright in here. #speaker:player
    }
- mirror_state == 0:
    { shuffle:
        //中 新家就在那里面的某个地方。
        - Somewhere out there is the new home. #speaker:player
        //中 我能看见自己的倒影，叠在星星上。
        - I can see my reflection laid over the stars. #speaker:player
    }
- mirror_state == 1:
    { shuffle:
        //中 星星越来越少了。还是我看得越来越远了？
        - There are fewer stars now. Or am I seeing further? #speaker:player
        //中 玻璃很凉。我感觉得到吗？
        - The glass is cold. Can I feel that? #speaker:player
    }
- mirror_state == 2:
    { shuffle:
        //中 外面没有声音。里面也快没有了。
        - No sound out there. Soon there'll be none in here. #speaker:player
        //中 很远很远的后面，有一颗被点燃的太阳。
        - Far, far behind us is a sun that someone set on fire. #speaker:player
    }
- mirror_state == 3:
    { shuffle:
        //中 玻璃后面是什么？只有更多的前方。
        - What's beyond the glass? Only more ahead. #speaker:player
        //中 如果我走进去，会冷吗？
        - If I walked into it, would it be cold? #speaker:player
    }
- mirror_state == 4:
    { shuffle:
        //中 玻璃上的倒影不是我。
        - The reflection in the glass isn't me. #speaker:player
        //中 星星在看我。
        - The stars are watching me. #speaker:player
    }
- else:
    { shuffle:
        //中 它在等我。
        - It's waiting for me. #speaker:player
        //中 前面。只有前面。
        - Ahead. Only ahead. #speaker:player
    }
}
-> DONE
