using System;
using System.Collections.Generic;

namespace TheLastBell.Interaction
{
    public sealed class SecurityMemorySequence
    {
        public const int TotalRounds = 11;
        public enum Result { Ignored, Correct, Retry, RoundComplete, Authorized }
        private readonly List<int> sequence = new List<int>(TotalRounds);
        private readonly Func<int> nextColor;
        private int inputIndex;
        private bool accepting;
        public int CompletedRounds { get; private set; }
        public int Round => Math.Min(TotalRounds, CompletedRounds + 1);
        public int Count => sequence.Count;
        public int this[int index] => sequence[index];
        public bool Complete => CompletedRounds == TotalRounds;

        public SecurityMemorySequence(Func<int> randomColor) => nextColor = randomColor;

        public void BeginDemonstration()
        {
            accepting = false;
            inputIndex = 0;
            if (!Complete && sequence.Count < Round)
                sequence.Add(nextColor());
        }

        public void EnableInput() => accepting = !Complete && sequence.Count == Round;
        public void Pause() => accepting = false;

        public Result Submit(int color)
        {
            if (!accepting || color < 0 || color > 3) return Result.Ignored;
            if (sequence[inputIndex] != color)
            {
                accepting = false;
                inputIndex = 0;
                return Result.Retry;
            }
            if (++inputIndex < sequence.Count) return Result.Correct;
            accepting = false;
            CompletedRounds++;
            return Complete ? Result.Authorized : Result.RoundComplete;
        }
    }
}
