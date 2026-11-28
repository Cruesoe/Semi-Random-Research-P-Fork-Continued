namespace CM_Semi_Random_Research
{
    public class ResearchRateInfo
    {
        public float AverageRate { get; set; }
        public int TotalSamples { get; set; }

        public string AverageRateFormatted => ResearchRateTracker.FormatRate(AverageRate);
    }
}
