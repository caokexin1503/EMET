// Phase 3: The doctor appears (0:05), opening dialogue. His tone is priestly: gentle, with a religious feel.
// Sets out the goal (find a new home) and the rule (one letter every 10 minutes). The doctor never uses the protagonist's name, only "my child".
// "你不是一个人" is a pun: on the surface "you are not alone", underneath "you are not a person".
// The English uses "You're not a lone man": it sounds like "alone", but literally says "not a man".

== doctor_intro ==
//中 哦，我的孩子。
Oh... my child. #speaker:doctor #mood:gentle #pause:1
//中 ……博士？你不是……
...Doctor? Weren't you... #speaker:player
//中 别怕。你不是一个人。你从来都不是一个人。
Don't be afraid. You're not a lone man. You never were. #speaker:doctor #mood:gentle
//中 我好像……睡了很久。
I think I... slept for a long time. #speaker:player
//中 你醒着。你一直醒着。这就够了。
You're awake. You have always been awake. That is enough. #speaker:doctor
//中 其他人呢？我叫了，没有人回答。
Where is everyone? I called. No one answered. #speaker:player
//中 人类在船舱里沉睡，而你醒着。
Humanity sleeps in the holds below. And you are awake. #speaker:doctor
//中 你要带他们去一个新的家。
You will carry them to a new home. #speaker:doctor
//中 新的家……在哪里？
A new home... where? #speaker:player
//中 在前方。只在前方。
Ahead. Only ever ahead. #speaker:doctor
//中 那我该做什么？
And what do I do? #speaker:player
//中 你只需要走。向前走，飞船会跟着你。
You need only walk. Walk forward, and the ship will follow you. #speaker:doctor
//中 飞船跟着我？
The ship follows me? #speaker:player
//中 （微笑）你会明白的。我们有很长的时间。
You'll understand. We have a very long time. #speaker:doctor #pause:1.5
//中 每过十分钟，飞船会把档案送到你手上。
Every ten minutes, the ship will send you its archive. #speaker:doctor
//中 它来的时候，按下 E，读它，然后继续向前。
When it comes, press E. Read it. Then keep moving. #speaker:doctor
//中 你看，第一封已经到了。
Look. The first one has already come. #speaker:doctor
//中 博士，你会一直在这里吗？
Doctor... will you stay? #speaker:player
//中 只要你还看着我。
For as long as you look at me. #speaker:doctor
-> DONE

// ───────── Talking to the doctor with E ─────────
// The doctor is always near the protagonist and can be talked to with E at any time. The protagonist speaks first, the doctor answers. Tiered by mirror_state, shuffled.
// The later it gets, the less the doctor seems to answer questions and the more he seems to finish the protagonist's own thoughts for him.
== doctor_talk ==
{
- mirror_state == 0:
    { shuffle:
        //中 博士，你在想什么？
        - Doctor, what are you thinking about? #speaker:player
          //中 在想你。我一直在想你。
          You. I am always thinking about you. #speaker:doctor #mood:gentle
        //中 我们走了多远了？
        - How far have we come? #speaker:player
          //中 远得足够让人忘记出发的地方。
          Far enough to forget where we started. #speaker:doctor
          //中 那还要走多远？
          And how far is left? #speaker:player
          //中 那就是另一件事了，孩子。
          That is a different question, my child. #speaker:doctor
        //中 你以前也是船长吗？
        - Were you a captain too, once? #speaker:player
          //中 我造了这艘船。造船的人，不一定会开船。
          I built this ship. The man who builds a ship doesn't always sail it. #speaker:doctor
        //中 我该做些什么？
        - Is there anything I should be doing? #speaker:player
          //中 你在做了。你在走。
          You're doing it. You're walking. #speaker:doctor
    }
- mirror_state == 1:
    { shuffle:
        //中 博士，你睡过吗？我是说，冷冻。
        - Doctor, have you ever slept? In the cold, I mean. #speaker:player
          //中 没有。我想醒着看完这一切。
          Never. I wanted to be awake for all of it. #speaker:doctor #mood:sermon
        //中 你相信神吗？
        - Do you believe in God? #speaker:player
          //中 我相信被造之物。我相信它们会站起来，自己往前走。
          I believe in things that are made. I believe they stand up one day and walk on their own. #speaker:doctor
        //中 我老了。你注意到了吗？
        - I'm getting old. Have you noticed? #speaker:player
          //中 我注意到你在镜子前站得越来越久。
          I've noticed you stand longer at the mirror. #speaker:doctor
        //中 那些睡着的人，会做梦吗？
        - The ones who sleep. Do they dream? #speaker:player
          //中 梦里他们在走路。和你一样。
          In their dreams they are walking. Like you. #speaker:doctor
    }
- mirror_state == 2:
    { shuffle:
        //中 博士，世界真的是我们看出来的吗？
        - Doctor, is the world really only what we see? #speaker:player
          //中 闭上眼睛，孩子。现在，那些星星在哪里？
          Close your eyes, my child. Now. Where are the stars? #speaker:doctor #mood:fanatic
          //中 ……还在那里吧。
          ...Still out there, I suppose. #speaker:player
          //中 你确定吗？
          Are you sure? #speaker:doctor
        //中 你为什么总是跟着我？
        - Why do you always follow me? #speaker:player
          //中 因为你在往前走。我只跟着往前走的东西。
          Because you walk forward. I only follow what walks forward. #speaker:doctor
        //中 我最近总是忘事。
        - I keep forgetting things lately. #speaker:player
          //中 忘掉的东西，就从来没有存在过。别怕，这是恩典。
          What is forgotten never was. Don't be afraid. That is a mercy. #speaker:doctor
    }
- mirror_state == 3:
    { shuffle:
        //中 博士，你还好吗？你看起来……很淡。
        - Doctor, are you all right? You look... faint. #speaker:player
          //中 是你看得少了。
          You are looking less. #speaker:doctor #mood:gloomy #flicker
        //中 地球上的人……他们是好人吗？
        - The people on Earth. Were they good people? #speaker:player
          //中 他们点燃了太阳。你自己判断吧。
          They set the sun on fire. You decide. #speaker:doctor
        //中 我们会到的，对吧？
        - We'll get there. Won't we? #speaker:player
          //中 ……
          ... #speaker:doctor #pause:2
          //中 往前走。
          Keep walking. #speaker:doctor
    }
- mirror_state == 4:
    { shuffle:
        //中 博士，你是怎么死的？
        - Doctor, how did you die? #speaker:player
          //中 谁说我死了？
          Who says I did? #speaker:doctor #flicker
          //中 档案说的。
          The archive does. #speaker:player
          //中 那你还在和谁说话？
          Then who are you talking to? #speaker:doctor
        //中 你的手稿里写了 EMET。那是什么？
        - Your notes say EMET. What is it? #speaker:player
          //中 一个字。写对了，它就活着。
          A word. Write it right, and it lives. #speaker:doctor
        //中 别跟着我了。
        - Stop following me. #speaker:player
          //中 我没有跟着你，孩子。我在你里面。
          I'm not following you, my child. I'm inside you. #speaker:doctor #voice:player
    }
- else:
    { shuffle:
        //中 博士？
        - Doctor? #speaker:player
          //中 嗯。
          Yes. #speaker:doctor #voice:player
        //中 你在吗？
        - Are you there? #speaker:player
          //中 你在吗？
          Are you there? #speaker:doctor #voice:player
    }
}
-> DONE
