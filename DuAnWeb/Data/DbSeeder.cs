using DuAnWeb.Models.Entities;
using DuAnWeb.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DuAnWeb.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext db,
        IPasswordHasher<User> passwordHasher,
        ILogger logger)
    {
        await SeedRolesAndUsersAsync(db, passwordHasher);
        await SeedTablesAsync(db);
        await SeedMenuAsync(db);
        logger.LogInformation("Database seed completed.");
    }

    private static async Task SeedRolesAndUsersAsync(ApplicationDbContext db, IPasswordHasher<User> passwordHasher)
    {
        var roleData = new[]
        {
            (Id: (byte)1, Code: "ADMIN", Name: "Quản trị viên"),
            (Id: (byte)2, Code: "CASHIER", Name: "Thu ngân"),
            (Id: (byte)3, Code: "KITCHEN", Name: "Nhà bếp")
        };

        foreach (var roleDataItem in roleData)
        {
            if (!await db.Roles.AnyAsync(x => x.RoleCode == roleDataItem.Code))
            {
                db.Roles.Add(new Role
                {
                    RoleId = roleDataItem.Id,
                    RoleCode = roleDataItem.Code,
                    RoleName = roleDataItem.Name
                });
            }
        }

        await db.SaveChangesAsync();

        var users = new[]
        {
            (Username: "admin", FullName: "Quản trị viên", Role: "ADMIN"),
            (Username: "cashier", FullName: "Nhân viên thu ngân", Role: "CASHIER"),
            (Username: "kitchen", FullName: "Nhân viên bếp", Role: "KITCHEN")
        };

        foreach (var item in users)
        {
            var role = await db.Roles.SingleAsync(x => x.RoleCode == item.Role);
            var user = await db.Users.SingleOrDefaultAsync(x => x.Username == item.Username);

            if (user == null)
            {
                user = new User
                {
                    Username = item.Username,
                    FullName = item.FullName,
                    RoleId = role.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                user.PasswordHash = passwordHasher.HashPassword(user, "123456");
                db.Users.Add(user);
                await db.SaveChangesAsync();
            }

            if (!await db.UserRoles.AnyAsync(x => x.UserId == user.UserId && x.RoleId == role.RoleId))
            {
                db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = role.RoleId });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedTablesAsync(ApplicationDbContext db)
    {
        for (var number = 1; number <= 20; number++)
        {
            var code = $"T{number:D2}";
            if (await db.RestaurantTables.AnyAsync(x => x.TableCode == code))
            {
                continue;
            }

            db.RestaurantTables.Add(new RestaurantTable
            {
                TableCode = code,
                TableName = $"Bàn {number:D2}",
                Capacity = 4,
                Status = TableStatus.EMPTY,
                IsActive = true,
                QrToken = new Guid($"00000000-0000-0000-0000-{number:D12}")
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedMenuAsync(ApplicationDbContext db)
    {
        if (await db.MenuCategories.AnyAsync(x => !x.IsDeleted))
        {
            return;
        }

        var categories = new[]
        {
            new MenuCategory { CategoryName = "Món khai vị", DisplayOrder = 1 },
            new MenuCategory { CategoryName = "Món chính", DisplayOrder = 2 },
            new MenuCategory { CategoryName = "Lẩu", DisplayOrder = 3 },
            new MenuCategory { CategoryName = "Đồ uống", DisplayOrder = 4 }
        };
        db.MenuCategories.AddRange(categories);
        await db.SaveChangesAsync();

        db.MenuItems.AddRange(
            new MenuItem { CategoryId = categories[0].CategoryId, ItemName = "Salad rau củ", Description = "Rau xanh và sốt mè rang.", Price = 45000 },
            new MenuItem { CategoryId = categories[0].CategoryId, ItemName = "Khoai tây chiên", Description = "Khoai giòn dùng kèm tương cà.", Price = 39000 },
            new MenuItem { CategoryId = categories[1].CategoryId, ItemName = "Cơm bò lúc lắc", Description = "Bò áp chảo, cơm và rau củ.", Price = 89000 },
            new MenuItem { CategoryId = categories[1].CategoryId, ItemName = "Gà nướng sốt tiêu", Description = "Gà nướng mềm, sốt tiêu đen.", Price = 99000 },
            new MenuItem { CategoryId = categories[2].CategoryId, ItemName = "Lẩu Thái hải sản", Description = "Nước lẩu chua cay cho 2-3 người.", Price = 269000 },
            new MenuItem { CategoryId = categories[2].CategoryId, ItemName = "Lẩu bò nấm", Description = "Bò, nấm và rau theo mùa.", Price = 289000 },
            new MenuItem { CategoryId = categories[3].CategoryId, ItemName = "Trà đào", Description = "Trà đào cam sả.", Price = 35000 },
            new MenuItem { CategoryId = categories[3].CategoryId, ItemName = "Nước suối", Description = "Chai 500ml.", Price = 15000 });

        await db.SaveChangesAsync();
    }
}
