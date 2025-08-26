namespace TeknolojeSP.DTOs.DashboardDTO
{
    public class DashboardCounterWrapperDTO
    {
        public DashboardChartDTO Last3Days { get; set; }
        public DashboardChartDTO Last7Days { get; set; }
        public DashboardChartDTO Last30Days { get; set; }
    }
}
