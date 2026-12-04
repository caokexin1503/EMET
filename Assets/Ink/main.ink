// [E]MET — main Ink file. All text (dialogue, letters, object monologues, line pools, black-screen text) lives in Ink.
// The game ships in English only. The "//中" comment above each English line is the Chinese tone draft; it is not in the game and is for the writers only.
// Tools/ink_to_script.py exports them into a bilingual Chinese/English script.
//
// Speaker and staging cues are end-of-line tags:
//   #speaker:player / #speaker:doctor      speaker (protagonist Adam / Dr. Loew)
//   #mood:gentle|sermon|fanatic|gloomy     doctor's tone (maps to DoctorMood)
//   #pause:1.5                             extra pause after this line (seconds)
//   #shake                                 bubble shakes
//   #flicker                               doctor flickers
//   #voice:player                          doctor speaks in the protagonist's voice (Phase 5)
//   #thought                               protagonist's inner voice (different bubble style, not spoken aloud)
//   #doctor_vanish                         doctor slowly vanishes (Phase 5)
//   #show_year                             flash the current ship year at the top left (when the protagonist doubts the doctor)
// Globals synced from C#: phase mirror_state letters_read ship_year
// Line pools and object monologues are tiered by mirror_state (0 young / 1 middle-aged / 2 old / 3 decaying / 4 metal skull flash / 5 tentacles),
// because the Voyage phase spans 90 minutes, so mirror_state is finer-grained than phase.

VAR phase = 0
VAR mirror_state = 0
VAR letters_read = 0
VAR ship_year = 0   // ship year = seconds played; written before PlaytimeHUD reads hint_year

INCLUDE screens.ink
INCLUDE awake.ink
INCLUDE doctor.ink
INCLUDE letters.ink
INCLUDE objects.ink
INCLUDE doubt.ink
INCLUDE pools.ink

-> DONE
