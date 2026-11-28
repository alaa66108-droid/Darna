using Microsoft.EntityFrameworkCore;

namespace Darana.Data;

public static class DbSeeder
{
    public static Task Run(AppDbContext db)
    {
        _ = db;
        return Task.CompletedTask;
    }
}
