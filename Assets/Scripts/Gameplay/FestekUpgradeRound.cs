using System;

namespace TheLastBell.Gameplay
{
    public sealed class FestekUpgradeRound
    {
        public const int Required = 10;
        private readonly int[] colors = new int[Required];
        public int Successes { get; private set; }
        public bool Complete => Successes == Required;
        public int Target => colors[Math.Min(Successes, Required - 1)];
        public float Duration => 4.5f - 2.2f * Math.Min(Successes, Required - 1) / (Required - 1);
        public float Age { get; private set; }
        public float Horizontal { get; private set; } = .5f;
        public bool Waiting { get; private set; }
        public enum Outcome { Running, Correct, Wrong, Complete }

        public FestekUpgradeRound(int seed)
        {
            var random = new Random(seed);
            int offset = random.Next(4);
            for (int i = 0; i < Required; i++) colors[i] = (i + offset) % 4;
            for (int i = Required - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (colors[i], colors[other]) = (colors[other], colors[i]);
            }
        }

        public static int Zone(float normalized) => Math.Min(3, (int)(4f * Math.Clamp(normalized, 0f, 1f)));
        public void Move(float normalized)
        {
            if (!Waiting && !Complete && float.IsFinite(normalized))
                Horizontal = Math.Clamp(normalized, 0f, 1f);
        }

        public void Next()
        {
            if (Complete) return;
            Age = 0f;
            Horizontal = .5f;
            Waiting = false;
        }

        public Outcome Tick(float delta, bool paused)
        {
            if (paused || Waiting || Complete || delta <= 0f || !float.IsFinite(delta)) return Outcome.Running;
            Age += delta;
            if (Age < Duration) return Outcome.Running;
            Waiting = true;
            if (Zone(Horizontal) != Target) return Outcome.Wrong;
            Successes++;
            return Complete ? Outcome.Complete : Outcome.Correct;
        }
    }
}
