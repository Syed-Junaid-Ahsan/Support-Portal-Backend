using TeknolojeSP.DTOs.CommentDTO;

namespace TeknolojeSP.DTOs.TicketHistoryDTO
{
    public class TicketFullDetailDTO
    {
        public TicketHistoryDetailsDTO TicketDetails { get; set; } = null!;
        public List<TicketHistoryDetailTimeLineDTO> TicketHistoryTimeline { get; set; } = new();
        public List<CommentReadDTO> Comments { get; set; } = new();
    }
}
