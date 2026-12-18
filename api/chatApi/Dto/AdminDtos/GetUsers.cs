using chatApi.Entity;

namespace chatApi.Dto.AdminDtos
{
    public class SingleUserDto
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public Role UserRole { get; set; }
        public bool IsSuspended { get; set; }
    }

    public class GetUsers
    {
        public List<SingleUserDto> Users { get; set; } = [];
    }
}
