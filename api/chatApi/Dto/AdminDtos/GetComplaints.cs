namespace chatApi.Dto.AdminDtos
{
    public class GetComplaints
    {
        public List<ComplaintDto> Complaints { get; set; } = [];
    }

    public class ComplaintDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? Image { get; set; }
        public DateTime Date { get; set; }
        public string Status { get; set; } = string.Empty;
    }

}
