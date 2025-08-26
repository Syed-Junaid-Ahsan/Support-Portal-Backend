namespace TeknolojeSP.DTOs.AuditLogDTO {
    public class AuditLogFilterRequestDTO {
        public int PageNumber { get; set; }
        public int PageSize { get; set; } = 20;
        public string? Action { get; set; }
        public string? EntityType { get; set; }
        public int? UserId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
