// Text on black screens and the notice screen. Not dialogue bubbles: typed out letter by letter (monospaced font) by the boot flow / 3D ending.
// BootFlow still has a hard-coded copy of the notice text; once wired, this file is the source of truth.

// Phase 1: the notice screen after clicking start and before the black-screen principle.
== screen_notice ==
//中 这段旅程大约需要两个小时。
This journey takes about two hours.
//中 它无法暂停，也无法存档。
It cannot be paused or saved.
//中 内容提示：本作涉及自杀主题。
Content note: this story deals with suicide.
-> DONE

// Phase 2 0:03:30: hint under the top-left timer; afterwards YEAR stays beside the timer. Ship year = seconds played.
== hint_year ==
//中 已经过去 {ship_year} 秒。
{ship_year} seconds have passed.
//中 在外面，诺德号已经航行了 {ship_year} 年。
Out there, the Nod has sailed for {ship_year} years.
-> DONE

// Phase 1: black screen, the principle typed out letter by letter, cursor blinking, holds two seconds before the screen brightens.
== screen_principle ==
principle:
  move forward
  do not harm humans
-> DONE

// Start of Phase 6: the principle returns, "do not harm humans" slowly fades, leaving only "move forward".
// The fade is done by staging; this file only holds the text. The second line carries the #fade tag.
== screen_principle_field ==
principle:
  move forward
  do not harm humans #fade
-> DONE

// Last frame of Phase 6: footsteps stop, full black, "mov" is typed, the cursor stops. No "The End".
== screen_end ==
mov
-> DONE
