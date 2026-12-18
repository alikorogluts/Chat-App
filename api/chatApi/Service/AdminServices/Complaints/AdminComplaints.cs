using chatApi.Data;
using chatApi.Dto.AdminDtos;
using chatApi.Entity;
using Microsoft.EntityFrameworkCore;

namespace chatApi.Service.AdminServices.Complaints
{
    public class AdminComplaints : IAdminComplaints
    {
        private readonly ChatDbContext _context;

        public AdminComplaints(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<GetComplaints> GetComplaints()
        {
            var complaintsList = await _context.Complaints.ToListAsync();

            var mappedComplaints = complaintsList.Select(c => new ComplaintDto
            {
                Id = c.ComplaintId,
                UserId = c.UserId.ToString(),
                Image = c.FileUrl,
                Date = c.CreatedAt,
                Title = c.Subject,
                Description = c.Description,
                Status = c.Status.ToString()
            }).ToList();

            return new GetComplaints
            {
                Complaints = mappedComplaints
            };
        }
        public async Task<ResultMessage> DeleteComplaints(int ComplaintsId)
        {
            var Complaints = await _context.Complaints.FindAsync(ComplaintsId);
            if (Complaints == null)
            {
                return new ResultMessage
                {
                    Success = false,
                    Message = "Şikayet silinemedi"
                };
            }

            _context.Complaints.Remove(Complaints);
            await _context.SaveChangesAsync();
            return new ResultMessage
            {
                Success = true,
                Message = "Şikayet silindi"
            };
        }

        public async Task<ResultMessage> UpdateComplaints(int ComplaintsId, ComplaintStatus status)
        {
            var Complaints = await _context.Complaints.FindAsync(ComplaintsId);
            if (Complaints == null)
            {
                return new ResultMessage
                {
                    Success = false,
                    Message = "Şikayet bulunamadı"
                };
            }
            Complaints.Status = status;
            _context.Complaints.Update(Complaints);
            await _context.SaveChangesAsync();
            return new ResultMessage
            {
                Success = true,
                Message = "Şikayet güncellendi"
            };
        }

    }
}
