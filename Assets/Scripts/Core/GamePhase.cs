namespace EMET
{
    /// <summary>Phase state machine (Technical Design · master clock and phase state machine).</summary>
    public enum GamePhase
    {
        Boot = 0,    // title screen → playtime and content notice → black-screen principle
        Awake = 1,   // protagonist alone in the study
        Doctor = 2,  // doctor appears, opening dialogue, letter 1
        Voyage = 3,  // letters 2–9
        Doubt = 4,   // letter 10 → doubt dialogue → walk to the glass → shatter → black
        Field = 5,   // load Field3D, FieldDirector takes over
        End = 6,     // black screen types "mov" → back to the title
    }

    public enum DoctorMood
    {
        Gentle = 0,
        Sermon = 1,
        Fanatic = 2,
        Gloomy = 3,
    }
}
