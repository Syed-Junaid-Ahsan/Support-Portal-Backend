namespace TeknolojeSP.DTOs.TciketDetailDTO
{
    public class CreateTicketDetailDto
    {
        public List<string> Priority { get; set; } = new List<string>();
        public List<string> Status { get; set; } = new List<string>();

        public List<CreateTciketProjectDTO> Projects { get; set; } = new List<CreateTciketProjectDTO>();
    }

    public class CreateTciketProjectDTO 
    {
       public int id { get; set; }
       public string name { get; set; }
    }
}
