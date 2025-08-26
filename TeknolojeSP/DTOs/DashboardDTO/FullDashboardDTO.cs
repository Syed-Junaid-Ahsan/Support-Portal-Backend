namespace TeknolojeSP.DTOs.DashboardDTO
{
    public class FullDashboardDTO
    {
        public List<DashboardReadDTO> InProgressTickets { get; set; } = new();
        public DashboardCounterWrapperDTO ChartData { get; set; }
        public DashboardCounterDTO CounterData { get; set; }
    }
}
