using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Resume.Data;

namespace Resume.Models.ResumeModels;

public class User : IdentityUser
{
}

public static class SeedUsers
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        if (await context.Users.AnyAsync())
        {
            return;
        }
        context.Users.AddRange(
                new User
                {
                    UserName = "WetNapkin123",
                },
                new User
                {
                    UserName = "ToeJam82",
                }
                );
        await context.SaveChangesAsync();
    }
}
