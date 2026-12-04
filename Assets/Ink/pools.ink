// Line pools and interludes. Tiered by mirror_state, shuffled.
// Interlude interlude_NN: scattered conversation between two letters, triggered by the timeline by minute (NN = minute); keep it quiet and short.
// Foreshadowing lines: "I don't think I've eaten in a long time. But I'm not hungry." "Your... programme. No. Your heart."

// ───────── Walking back with A ─────────
// When walking left for more than 2 s: fires the first time in each phase, then a 90 s cooldown. The image distorts slightly at the same time.
// In Phase 2 the doctor hasn't appeared yet, so the protagonist says it himself.
== pool_dont_look_back ==
{
- phase <= 1:
    { shuffle:
        //中 后面只有书架。
        - There's only the shelves behind me. #speaker:player
        //中 我好像不该往回走。
        - I don't think I'm meant to go back. #speaker:player
        //中 奇怪，往回走的时候，脚步很重。
        - Strange. My steps feel heavy going back. #speaker:player
    }
- mirror_state == 0:
    { shuffle:
        //中 孩子，别回头。
        - Don't look back, my child. #speaker:doctor #mood:gentle
        //中 前面，孩子。前面。
        - Ahead, my child. Ahead. #speaker:doctor
        //中 回头看的人，会变成盐柱。
        - Those who look back turn to salt. #speaker:doctor
    }
- mirror_state == 1:
    { shuffle:
        //中 你不该回头。
        - You shouldn't look back. #speaker:doctor
        //中 身后的路已经走完了。
        - The road behind is finished. #speaker:doctor
        //中 回头没有用，孩子。
        - Looking back does no good, my child. #speaker:doctor
    }
- mirror_state == 2:
    { shuffle:
        //中 你不该回头。你知道的。
        - You shouldn't look back. You know that. #speaker:doctor
        //中 后面只有他们烧掉的东西。
        - Behind us is only what they burned. #speaker:doctor
    }
- mirror_state == 3:
    { shuffle:
        //中 你没有身后。
        - You have no behind. #speaker:doctor #flicker
        //中 停下。转过去。
        - Stop. Turn around. #speaker:doctor
    }
- else:
    { shuffle:
        //中 你没有身后。从来都没有。
        - You have no behind. You never did. #speaker:doctor #flicker
        //中 你身后什么都没有。连你都没有。
        - There is nothing behind you. Not even you. #speaker:doctor #voice:player
    }
}
-> DONE

// ───────── Moving again after a long idle ─────────
// While idle the doctor turns transparent and the stars slow; as soon as the protagonist moves it all recovers, and one line plays.
== pool_idle_return ==
{
- phase <= 1:
    { shuffle:
        //中 星星刚才是不是慢下来了？
        - Did the stars slow down just then? #speaker:player #thought
        //中 我站了多久？
        - How long was I standing there? #speaker:player #thought
    }
- mirror_state == 0:
    { shuffle:
        //中 我还在。只要你还在走。
        - I'm still here. As long as you keep walking. #speaker:doctor #mood:gentle
        //中 你停了很久，孩子。星星都放慢了等你。
        - You stopped a long while, my child. The stars slowed down to wait. #speaker:doctor
    }
- mirror_state == 1:
    { shuffle:
        //中 刚才他差点不见了。
        - He almost disappeared just now. #speaker:player #thought
        //中 别停太久。
        - Don't stop too long. #speaker:doctor
    }
- mirror_state == 2:
    { shuffle:
        //中 你一停下，我就变薄了。
        - When you stop, I grow thin. #speaker:doctor
        //中 你看，你一动，世界就回来了。
        - You see? You move, and the world comes back. #speaker:doctor
    }
- mirror_state == 3:
    { shuffle:
        //中 别让我消失。
        - Don't let me vanish. #speaker:doctor #flicker
        //中 我刚才去了哪里？
        - Where did I just go? #speaker:doctor #flicker
    }
- else:
    { shuffle:
        //中 你不看我的时候，我在哪里？
        - Where am I when you aren't looking? #speaker:doctor #flicker
        //中 你不看我的时候，你又在哪里？
        - And where are you, when no one is looking at you? #speaker:doctor #voice:player
    }
}
-> DONE

// ───────── Interludes (triggered by the timeline by minute) ─────────

// 0:10 · gentle
== interlude_10 ==
//中 博士，你饿吗？
Doctor, are you hungry? #speaker:player
//中 我很久没有饿过了。
I haven't been hungry in a long time. #speaker:doctor #mood:gentle
//中 我也是。
Neither have I. #speaker:player
-> DONE

// 0:20 · gentle
== interlude_20 ==
//中 你的……程序——不，你的心。你的心还好吗？
Your... programme. No. Your heart. How is your heart? #speaker:doctor
//中 程序？
Programme? #speaker:player
//中 老人的口误。别在意。
An old man's slip. Never mind. #speaker:doctor
-> DONE

// 0:30 · protagonist talking to himself
== interlude_30 ==
//中 （心里）我好像很久没吃东西了，但我不饿。
I don't think I've eaten in a long time. But I'm not hungry. #speaker:player #thought
-> DONE

// 0:40 · sermon · Parable 1: the Ship of Theseus (memory and identity)
== interlude_40 ==
//中 孩子，我给你讲个故事。从前有一艘船，航行得太久了，木板一块一块烂掉。
Let me tell you a story, my child. There was once a ship that sailed so long its planks rotted, one by one. #speaker:doctor #mood:sermon
//中 船员每换下一块旧木板，就钉上一块新的。很多年以后，船上已经没有一块原来的木头了。
Each time a plank gave way, the crew nailed in a new one. Many years later, not one piece of the old wood remained. #speaker:doctor
//中 那它还是原来那艘船吗？
Was it still the same ship? #speaker:doctor
//中 ……我不知道。
...I don't know. #speaker:player
//中 船员们说是。因为他们记得它。是记忆让它还是它。记忆是唯一不会烂的龙骨。
The crew said yes. Because they remembered her. Memory kept her the same ship. Memory is the only keel that never rots. #speaker:doctor
//中 那如果没有人记得了呢？
And if no one remembers? #speaker:player
//中 那它就只是一堆漂在水上的木头。
Then it is only wood, floating on the water. #speaker:doctor
-> DONE

// 0:50 · evasive
== interlude_50 ==
//中 博士，你小时候是什么样子？
Doctor, what were you like as a child? #speaker:player
//中 我不记得了。你呢？
I don't remember. And you? #speaker:doctor
//中 我……
I... #speaker:player #pause:2
//中 你看，我们都一样。
You see? We're the same. #speaker:doctor
//中 没有童年的人，也算是人吗？
Is someone with no childhood still a person? #speaker:player #thought
-> DONE

// 1:00 · fanatic turning gloomy · Parable 2: the people in the cave (watching the fire, turning around)
// Echoes "don't look back": the moment someone in the cave turns around, the fire goes out.
== interlude_60 ==
//中 你听过洞穴的故事吗？一群人被锁在洞里，脸朝着墙，一辈子只看见墙上的影子。
Have you heard the story of the cave? People chained inside it, facing the wall, seeing nothing their whole lives but shadows on the stone. #speaker:doctor #mood:fanatic
//中 他们身后有一堆火。影子是火光投出来的，可他们以为影子就是全部。
Behind them burned a fire. The shadows were cast by its light, but they believed the shadows were all there was. #speaker:doctor
//中 有一个人挣脱了锁链，回过头，看见了火。
One of them slipped his chains, turned around, and saw the fire. #speaker:doctor
//中 后来呢？他走出洞，看见了太阳？
And then? He walked out of the cave and saw the sun? #speaker:player
//中 旧的故事是这样讲的。可在我们的宇宙里，他一回头，火就灭了。
That's how the old story goes. But in our universe, the moment he turned around, the fire went out. #speaker:doctor #mood:gloomy
//中 因为那堆火，只在他们相信影子的时候才烧着。
Because the fire only ever burned while they believed in the shadows. #speaker:doctor
//中 墙黑了，洞黑了，所有人都看不见了。是他的怀疑把光放走的。
The wall went dark. The cave went dark. No one could see anything. It was his doubt that let the light out. #speaker:doctor
//中 所以你才叫我别回头。
So that's why you tell me not to look back. #speaker:player
//中 我从来没说过洞外面没有太阳，孩子。我只是说，我们已经回不去看了。
I never said there was no sun outside, my child. Only that we can no longer go back and look. #speaker:doctor
-> DONE

// 1:10 · gloomy
== interlude_70 ==
//中 你知道吗，孩子，从前有个拉比，用河边的泥捏了一个人。
Do you know, my child, there was once a rabbi who shaped a man out of river clay. #speaker:doctor #mood:gloomy
//中 他在它额头上写了一个字，它就站起来了。
He wrote one word on its forehead, and it stood up. #speaker:doctor
//中 后来呢？
And then? #speaker:player
//中 后来……我不讲了。这个故事的结局不好。
Then... no. I won't tell it. It doesn't end well. #speaker:doctor
-> DONE

// 1:20 · gloomy
== interlude_80 ==
//中 我刚才数了数星星。比上次少了。
I counted the stars just now. There are fewer than last time. #speaker:player
//中 是你看得少了。
You're looking less. #speaker:doctor #flicker
-> DONE

// 1:30 · flicker
== interlude_90 ==
//中 （博士的嘴动了，没有声音）
... #speaker:doctor #flicker #pause:2
//中 博士，你刚才说什么？
Doctor, did you say something? #speaker:player
//中 我说——别停。
I said: don't stop. #speaker:doctor
-> DONE
