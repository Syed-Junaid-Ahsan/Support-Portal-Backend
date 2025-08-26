namespace TeknolojeSP.Enums
{
    public enum TicketStatus
    {     
        Open,
        Pending, //is ko kahi bhi add nhi krna he jab ticket create hoga us waqat ho khud he under review me chala jayega jo ke hoga pending.
        InProgress,
        SendToQA,
        InQAReview,
        Fixed,
        ReOpen,
        Closed,
    }
}
