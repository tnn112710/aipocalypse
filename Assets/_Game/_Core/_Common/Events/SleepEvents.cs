namespace MB13.Aipocalypse.Core.Events
{
    // A sleep in bed moved to another stage (SleepService). Asleep: the hours are passing. Waking: the eyes just opened
    // (true once, on that stage's start).
    public readonly struct SleepStageChanged
    {
        public readonly bool Asleep;
        public readonly bool Waking;

        public SleepStageChanged(bool asleep, bool waking)
        {
            Asleep = asleep;
            Waking = waking;
        }
    }
}
