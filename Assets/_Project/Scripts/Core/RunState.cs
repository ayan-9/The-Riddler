using System;
using System.Collections.Generic;

namespace Riddler.Core
{
    /// <summary>
    /// Everything that belongs to one investigation run. A death throws the whole run away (permadeath)
    /// and a new seed regenerates every puzzle variant.
    /// </summary>
    [Serializable]
    public class RunState
    {
        public int seed;
        public int runNumber = 1;
        public int missionIndex;            // 0-based index into MissionCatalog
        public int objectiveStep;           // step inside the current mission
        public List<int> solvedRiddles = new List<int>();
        public List<string> evidence = new List<string>();
        public List<int> hintsUsed = new List<int>();
        public int wrongAnswers;
        public int deaths;
        public float playTimeSeconds;
        public bool openingSeen;

        public static RunState CreateNew(int runNumber, int previousDeaths)
        {
            return new RunState
            {
                seed = NewSeed(),
                runNumber = runNumber,
                deaths = previousDeaths
            };
        }

        public static int NewSeed()
        {
            // Mix time and a GUID so two runs started in the same tick still differ.
            unchecked
            {
                int a = Environment.TickCount;
                int b = Guid.NewGuid().GetHashCode();
                int s = (a * 397) ^ b;
                return s == int.MinValue ? 1 : Math.Abs(s) % 900000 + 100000; // readable 6-digit seed
            }
        }

        public bool IsSolved(int riddle) => solvedRiddles.Contains(riddle);
        public bool HasEvidence(string id) => evidence.Contains(id);
    }
}
