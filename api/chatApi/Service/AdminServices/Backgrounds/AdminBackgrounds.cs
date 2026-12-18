using chatApi.Data;
using chatApi.Dto.AdminDtos;
using Microsoft.EntityFrameworkCore;
using chatApi.Entity;

namespace chatApi.Service.AdminServices.Backgrounds
{
    public class AdminBackgrounds : IAdminBackgrounds
    {
        private readonly ChatDbContext _context;
        public AdminBackgrounds(ChatDbContext context)
        {
            _context = context;
        }

        public async Task<GetBackgrounds> GetBackgroundsAsync()
        {
            var result = await _context.Backgrounds.ToListAsync();
            var backgrounds = result.Select(b => new SingleBackgrounds
            {
                ImageId = b.id,
                MobileUrl = b.Mobil,
                WebUrl = b.Web
            }).ToList();

            return new GetBackgrounds
            {
                Images = backgrounds
            };

        }

        public async Task<ResultSaveMessage> AddBackgroundAsync(string mobileUrl, string webUrl)
        {
            var background = new Background
            {
                Mobil = mobileUrl,
                Web = webUrl
            };

            _context.Backgrounds.Add(background);
            await _context.SaveChangesAsync();

            return new ResultSaveMessage
            {
                Success = true,
                Message = "Arkaplan resmi başarılı bir şekilde yüklendi",
                Id = background.id
            };
        }

        public async Task<ResultMessage> DeleteBackgroundAsync(int id)
        {
            var background = await _context.Backgrounds.FindAsync(id);
            if (background == null)
            {
                return new ResultMessage
                {
                    Success = false,
                    Message = " Arka plan resimi silinemedi"
                };
            }
            _context.Backgrounds.Remove(background);
            await _context.SaveChangesAsync();
            return new ResultMessage
            {
                Success = true,
                Message = "Arkaplan resmi başarılı bir şekilde silindi"
            };
        }

        public async Task<ResultMessage> UpdateBackgroundAsync(int id, string mobileUrl, string webUrl)
        {
            var background = await _context.Backgrounds.FindAsync(id);
            if (background == null)
            {
                return new ResultMessage
                {
                    Success = false,
                    Message = "Arka plan resmi bulunamadı"
                };
            }
            background.Mobil = mobileUrl;
            background.Web = webUrl;
            _context.Backgrounds.Update(background);
            await _context.SaveChangesAsync();
            return new ResultMessage
            {
                Success = true,
                Message = "Arkaplan resmi başarılı bir şekilde güncellendi"
            };
        }
    }
}
