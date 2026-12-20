namespace Riddler.Core
{
    public class MissionInfo
    {
        public int number; public string chapter, title, summary; public int riddle; public bool playable;
        public MissionInfo(int n, string ch, string t, int riddle, bool playable, string s)
        { number = n; chapter = ch; title = t; this.riddle = riddle; this.playable = playable; summary = s; }
    }

    /// <summary>
    /// The 25-mission story structure. Every mission is reachable in one run: missions 1-4 in the
    /// open world, 5-23 through their riddles on the laptop (unlocked one at a time after riddle 2),
    /// 24 the rooftop confrontation and 25 the countdown finale.
    /// </summary>
    public static class MissionCatalog
    {
        public static readonly MissionInfo[] All =
        {
            new MissionInfo(1,  "PROLOGUE - THE CALL", "The Detective", 0, true, "A rainy night in a dark apartment. A knock at the door."),
            new MissionInfo(2,  "PROLOGUE - THE CALL", "The President's Death", 0, true, "Bilal brings the news - and the Riddler's first message, addressed to you."),
            new MissionInfo(3,  "CHAPTER 1 - THE FIRST MESSAGE", "The Hidden Photograph", 1, true, "The photo's metadata remembers where it was taken."),
            new MissionInfo(4,  "CHAPTER 1 - THE FIRST MESSAGE", "Caesar's Revenge", 2, true, "A shifted letter taped under a counter in Saddar."),
            new MissionInfo(5,  "CHAPTER 1 - THE FIRST MESSAGE", "The Invisible Message", 3, true, "A courier's photograph is heavier than it should be."),
            new MissionInfo(6,  "CHAPTER 1 - THE FIRST MESSAGE", "The Last Connection", 4, true, "Firewall flows from the Governor House annex."),
            new MissionInfo(7,  "CHAPTER 1 - THE FIRST MESSAGE", "Malicious Intent", 5, true, "A fake Windows update on the annex workstation."),
            new MissionInfo(8,  "CHAPTER 2 - THE DIGITAL TRAIL", "Binary Confession", 6, true, "A billboard on Shahrah-e-Faisal glitches for nine seconds."),
            new MissionInfo(9,  "CHAPTER 2 - THE DIGITAL TRAIL", "Deleted Evidence", 7, true, "A USB drive in the sniper's rented room."),
            new MissionInfo(10, "CHAPTER 2 - THE DIGITAL TRAIL", "The Insider", 8, true, "Who opened the restricted archive at 2 a.m.? (first associate confrontation)"),
            new MissionInfo(11, "CHAPTER 2 - THE DIGITAL TRAIL", "Fingerprint of a File", 9, true, "Four copies of a witness statement. One is honest."),
            new MissionInfo(12, "CHAPTER 2 - THE DIGITAL TRAIL", "The Forgotten Password", 10, true, "The courier's phone, locked with the things he loves."),
            new MissionInfo(13, "CHAPTER 3 - THE NETWORK", "The False Certificate", 11, true, "Police logins intercepted through a forged certificate."),
            new MissionInfo(14, "CHAPTER 3 - THE NETWORK", "DNS Trail", 12, true, "Data smuggled out inside DNS queries."),
            new MissionInfo(15, "CHAPTER 3 - THE NETWORK", "The Broken Key", 13, true, "A signed order. Three lieutenants. One key fits."),
            new MissionInfo(16, "CHAPTER 3 - THE NETWORK", "Time Doesn't Lie", 14, true, "Four clocks, four time zones, one true sequence."),
            new MissionInfo(17, "CHAPTER 3 - THE NETWORK", "The Phishing Trap", 15, true, "How the motorcade detail was compromised. (warehouse raid - combat)"),
            new MissionInfo(18, "CHAPTER 4 - THE TRUTH", "The Hidden Archive", 16, true, "An evidence pack about traffic signals."),
            new MissionInfo(19, "CHAPTER 4 - THE TRUTH", "The Source Code", 17, true, "A logic bomb in the traffic controller firmware."),
            new MissionInfo(20, "CHAPTER 4 - THE TRUTH", "The Memory Fragment", 18, true, "A process that pretends to be Windows."),
            new MissionInfo(21, "CHAPTER 4 - THE TRUTH", "The Digital Identity", 19, true, "Many names lead to one man: Rehan Siddiqui."),
            new MissionInfo(22, "CHAPTER 4 - THE TRUTH", "A Father's Puzzle", 0, false, "Ali's room. Every riddle was a game his son once played."),
            new MissionInfo(23, "FINALE - THE LAST QUESTION", "The Final Encryption", 20, true, "The keyword was a confession all along."),
            new MissionInfo(24, "FINALE - THE LAST QUESTION", "The Riddler", 0, true, "Capture and confrontation. (cinematic playable from the Archive)"),
            new MissionInfo(25, "FINALE - THE LAST QUESTION", "The Last Question", 0, true, "Race to the traffic control room. Disarm the city. Epilogue cinematic playable from the Archive."),
        };
    }
}
