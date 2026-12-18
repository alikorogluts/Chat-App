using chatApi.Dto.AdminDtos;
using System.Globalization;
using System.Text.Json;
using System.IO;

namespace chatApi.Service.AdminServices.Log
{
    public class AdminLogs : IAdminLogs
    {
        public async Task<List<DisplayLogDto>> GetAllLogsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var logsDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
            if (!Directory.Exists(logsDir))
                throw new DirectoryNotFoundException("Logs klasörü bulunamadı.");

            var files = Directory.GetFiles(logsDir, "logs*.json");

            // Tarih filtreleme varsa dosya isimlerinden tarih çıkarıp filtrele
            var filteredFiles = files.Where(f =>
            {
                var fileName = Path.GetFileNameWithoutExtension(f); // logsYYYYMMDD
                var datePart = fileName.Substring(4); // YYYYMMDD
                if (DateTime.TryParseExact(datePart, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fileDate))
                {
                    bool isAfterFrom = !fromDate.HasValue || fileDate >= fromDate.Value.Date;
                    bool isBeforeTo = !toDate.HasValue || fileDate <= toDate.Value.Date;
                    return isAfterFrom && isBeforeTo;
                }
                return false;
            }).ToList();

            var allLogs = new List<DisplayLogDto>();
            int idCounter = 1;

            foreach (var file in filteredFiles.OrderBy(f => f))
            {
                // Dosyayı paylaşım modunda aç, böylece kilitlenme önlenir
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(stream);

                while (await reader.ReadLineAsync() is string line)
                {

                    try
                    {
                        var parsed = JsonSerializer.Deserialize<JsonElement>(line);
                        var dto = LogTransformer.ToDisplayLog(parsed, idCounter++);
                        allLogs.Add(dto);
                    }
                    catch
                    {
                        // Ayrıştırılamayan satırları atla
                    }
                }
            }

            return allLogs;
        }

        public async Task<LogStatDto> GetMonthlyLogStatsAsync()
        {
            var logs = await GetAllLogsAsync(); // Zaten tüm logları okuyorsun

            var grouped = logs
                .GroupBy(log =>
                {
                    DateTime.TryParse(log.Timestamp, out var dt);
                    return new DateTime(dt.Year, dt.Month, 1); // Ay bazında grupla
                })
                .OrderByDescending(g => g.Key)
                .ToList();

            if (grouped.Count < 2)
            {
                return new LogStatDto
                {
                    Title = "Aylık Log Sayısı",
                    Value = grouped.FirstOrDefault()?.Count() ?? 0,
                    Change = "0%",
                    Icon = "equal"
                };
            }

            var currentMonth = grouped[0];
            var previousMonth = grouped[1];

            int currentCount = currentMonth.Count();
            int previousCount = previousMonth.Count();

            double changeRatio = previousCount == 0 ? 100 : ((double)(currentCount - previousCount) / previousCount) * 100;
            string icon = changeRatio switch
            {
                > 0 => "up",
                < 0 => "down",
                _ => "equal"
            };

            return new LogStatDto
            {
                Title = "Aylık Log Sayısı",
                Value = currentCount,
                Change = $"{changeRatio:F1}%",
                Icon = icon
            };
        }

        public static class LogTransformer
        {
            public static DisplayLogDto ToDisplayLog(JsonElement log, int id)
            {
                string GetString(JsonElement elem, string propName)
                {
                    if (elem.TryGetProperty(propName, out var val))
                    {
                        if (val.ValueKind == JsonValueKind.String)
                            return val.GetString()!;
                        else
                            return val.ToString()!;
                    }
                    return "";
                }

                // Timestamp
                string timestamp = GetString(log, "Timestamp");

                // Type (Level)
                string type = GetString(log, "Level").ToLower();
                if (string.IsNullOrEmpty(type))
                    type = "info";

                // Properties objesi
                string user = "system";
                string ip = "unknown";
                string details = "";
                if (log.TryGetProperty("Properties", out var properties))
                {
                    user = GetString(properties, "User");
                    if (string.IsNullOrEmpty(user))
                        user = "system";

                    ip = GetString(properties, "IP");
                    if (string.IsNullOrEmpty(ip))
                        ip = "unknown";

                    // Details için çeşitli alternatifler
                    details = GetString(properties, "HostingRequestFinishedLog");
                    if (string.IsNullOrEmpty(details))
                        details = GetString(properties, "HostingRequestStartingLog");
                    if (string.IsNullOrEmpty(details))
                        details = GetString(properties, "commandText");
                }

                // Action için MessageTemplate veya Message al
                string action = GetString(log, "MessageTemplate");
                if (string.IsNullOrEmpty(action))
                    action = GetString(log, "Message");
                if (string.IsNullOrEmpty(action))
                    action = "Belirtilmedi";

                // Eğer detay boşsa action ile doldur
                if (string.IsNullOrEmpty(details))
                    details = action;

                return new DisplayLogDto
                {
                    Id = id,
                    Timestamp = timestamp,
                    Type = type,
                    User = user,
                    Action = action.Replace("{", "").Replace("}", ""),
                    Details = details,
                    Ip = ip
                };
            }
        }
    }
}
