namespace Riddler.Core
{
    public static class SceneIds
    {
        public const string MainMenu = "MainMenu";
        public const string Prologue = "Prologue";          // apartment + Saddar street (missions 1-4)
        public const string Confrontation = "Confrontation"; // mission 24 cinematic
        public const string Finale = "Finale";               // mission 25: the ride, the countdown, the last task, both endings
        public const string JokerEnding = "JokerEnding";     // post-story epilogue

        public static readonly string[] All = { MainMenu, Prologue, Confrontation, Finale, JokerEnding };
    }

    public enum SceneKind { MainMenu, Prologue, Confrontation, JokerEnding, Finale }
}
