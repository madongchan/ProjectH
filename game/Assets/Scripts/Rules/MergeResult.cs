namespace Hamster.Rules
{
    public readonly struct MergeResult
    {
        internal MergeResult(int newTier, int earned)
        {
            NewTier = newTier;
            Earned = earned;
        }

        public bool CreatesCoin => NewTier >= 0;
        public int NewTier { get; }
        public int Earned { get; }
    }
}
