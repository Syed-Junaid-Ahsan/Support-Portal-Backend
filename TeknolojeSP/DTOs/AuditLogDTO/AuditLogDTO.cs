namespace TeknolojeSP.DTOs.AuditLogDTO {
    public class AuditLogDTO {
        public int Id { get; set; }
        public string Action { get; set; } 
        public string EntityType { get; set; }
        public int? EntityId { get; set; } 
        public int? UserId { get; set; }
        public int? SessionId { get; set; }
        public string? Email { get; set; }
        public string IpAddress { get; set; }
        public string DeviceType { get; set; }
        public string Client { get; set; }
        public string Os { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public string Details { get; set; } 
        public bool IsSuccess { get; set; } 
    }
}
