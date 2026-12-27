namespace Elements
{
    public struct CriticalData
    {
        public DoubleWithEx critVar { get; set; }
        public double CriticalRate { get; set; }
        public LongWithEx ExpectedDamage;
        public LongWithEx ExpectedDamageNotCritical { get; set; }
        public LongWithEx ExpectedDamageForEnergyCalc { get; set; }
        internal int PreRollId;
        public bool IsCritical { get; set; }
        public bool ExpectedIsNoDamageByResist { get; set; }
    }
}
