using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace chatApi.Data;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    public ChatDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__ChatApiDb")
            ?? throw new InvalidOperationException("Set ConnectionStrings__ChatApiDb.");
        return new ChatDbContext(new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlServer(connection).Options);
    }
}
