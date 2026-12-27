namespace Elements
{
    public class CriticalData
    {
        public DoubleWithEx critVar { get; set; }
        public double CriticalRate { get; set; }
        public LongWithEx ExpectedDamage { get; set; }
        public LongWithEx ExpectedDamageNotCritical { get; set; }
        public LongWithEx ExpectedDamageForEnergyCalc { get; set; }
        public bool IsCritical { get; set; }
        public bool ExpectedIsNoDamageByResist { get; set; }
    }
}
