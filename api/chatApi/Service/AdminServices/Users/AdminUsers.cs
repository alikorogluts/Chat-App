using chatApi.Data;
using chatApi.Dto.AdminDtos;
using chatApi.Entity;
using Microsoft.EntityFrameworkCore;

namespace chatApi.Service.AdminServices.Users
{
    public class AdminUsers : IAdminUsers
    {
        private readonly ChatDbContext _context;

        public AdminUsers(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<GetUsers> GetUsers()
        {
            var entities = await _context.Users.ToListAsync();

            var usersDto = entities.Select(u => new SingleUserDto
            {
                UserId = u.UserId,
                UserName = u.Username,
                Email = u.Email,
                UserRole = u.Role,
                IsSuspended = u.IsSuspended
            }).ToList();

            return new GetUsers
            {
                Users = usersDto
            };
        }

        public async Task<ResultMessage> UpdateUserRole(int userId, Role role)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new ResultMessage
                {
                    Success = false,
                    Message = "Kullanıcı bulunamadı"
                };
            }
            user.Role = role;
            await _context.SaveChangesAsync();
            return new ResultMessage
            {
                Success = true,
                Message = "Kullanıcı rolü başarılı bir şekilde yenilendi"
            };
        }

        public async Task<ResultMessage> SuspendUser(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new ResultMessage
                {
                    Success = false,
                    Message = "Kullanıcı bulunamadı"
                };
            }
            if (user.IsSuspended)
            {
                user.IsSuspended = false;
                await _context.SaveChangesAsync();

                return new ResultMessage
                {
                    Success = true,
                    Message = "Kullanıcı hesabı aktif"
                };
            }
            user.IsSuspended = true;
            await _context.SaveChangesAsync();
            return new ResultMessage
            {
                Success = true,
                Message = "Kullanıcı askıya alındı"
            };
        }

    }
}
