using TeknolojeSP.DTOs.DashboardDTO;

namespace TeknolojeSP.DTOs.AdminDashboardDTO
{
    public class AdminDashboardWrapperDTO
    {
        public GroupDashboardDTO allData { get; set; } = null!;
        public GroupDashboardDTO last7Days { get; set; } = null!;
        public GroupDashboardDTO last30Days { get; set; } = null!;
        public GroupDashboardDTO last1Years { get; set; } = null!;

    }
}
