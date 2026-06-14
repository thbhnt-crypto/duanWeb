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
            var role = await db.Roles.SingleOrDefaultAsync(x => x.RoleCode == roleDataItem.Code);
            if (role == null)
            {
                db.Roles.Add(new Role
                {
                    RoleId = roleDataItem.Id,
                    RoleCode = roleDataItem.Code,
                    RoleName = roleDataItem.Name
                });
                continue;
            }

            role.RoleName = roleDataItem.Name;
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
            else
            {
                user.FullName = item.FullName;
                user.RoleId = role.RoleId;
                user.IsActive = true;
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
            var table = await db.RestaurantTables.SingleOrDefaultAsync(x => x.TableCode == code);
            if (table == null)
            {
                db.RestaurantTables.Add(new RestaurantTable
                {
                    TableCode = code,
                    TableName = $"Bàn {number:D2}",
                    Capacity = 4,
                    Status = TableStatus.EMPTY,
                    IsActive = true,
                    QrToken = new Guid($"00000000-0000-0000-0000-{number:D12}")
                });
                continue;
            }

            table.TableName = $"Bàn {number:D2}";
            table.Capacity ??= 4;
            table.IsActive = true;
            table.QrToken = new Guid($"00000000-0000-0000-0000-{number:D12}");
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedMenuAsync(ApplicationDbContext db)
    {
        var now = DateTime.Now;
        var hotpot = await EnsureCategoryAsync(db, "Lẩu", 1, now);
        var grill = await EnsureCategoryAsync(db, "Món nướng", 2, now);
        var drinks = await EnsureCategoryAsync(db, "Đồ uống", 3, now);
        var desserts = await EnsureCategoryAsync(db, "Tráng miệng", 4, now);
        await db.SaveChangesAsync();

        var menuItems = new[]
        {
            (Category: hotpot, Name: "Lẩu Thái Chopper hải sản", Price: 269000m, Description: "Nước lẩu chua cay, tôm mực và rau ăn kèm cho 2-3 người.", Image: "/images/menu/lau-thai-hai-san.jpg"),
            (Category: hotpot, Name: "Lẩu bò Mỹ nhúng nấm", Price: 289000m, Description: "Bò Mỹ thái lát, nấm kim châm và nước dùng thanh ngọt.", Image: "/images/menu/lau-bo-my-nam.jpg"),
            (Category: hotpot, Name: "Lẩu kim chi hải sản", Price: 279000m, Description: "Vị kim chi cay nhẹ, hải sản tươi và topping đậm đà.", Image: "/images/menu/lau-kim-chi-hai-san.jpg"),
            (Category: hotpot, Name: "Lẩu gà lá é Đà Lạt", Price: 249000m, Description: "Gà mềm, nước dùng thơm lá é, cay nhẹ và ấm vị.", Image: "/images/menu/lau-ga-la-e.jpg"),
            (Category: grill, Name: "Ba chỉ bò Mỹ sốt tiêu đen", Price: 89000m, Description: "Ba chỉ bò Mỹ thái lát, sốt tiêu đen thơm nồng.", Image: "/images/menu/ba-chi-bo-sot-tieu-den.jpg"),
            (Category: grill, Name: "Dẻ sườn bò nướng sốt Chopper", Price: 119000m, Description: "Dẻ sườn bò mềm, tẩm sốt đặc trưng của quán.", Image: "/images/menu/de-suon-bo-nuong.jpg"),
            (Category: grill, Name: "Gà đùi rút xương teriyaki", Price: 69000m, Description: "Đùi gà rút xương mềm mọng, sốt teriyaki ngọt thơm.", Image: "/images/menu/ga-dui-teriyaki.jpg"),
            (Category: grill, Name: "Tôm sú nướng bơ tỏi", Price: 129000m, Description: "Tôm sú chắc thịt, thơm bơ tỏi khi nướng.", Image: "/images/menu/tom-su-nuong-bo-toi.jpg"),
            (Category: grill, Name: "Hàu nướng phô mai", Price: 99000m, Description: "Hàu béo phủ phô mai nướng nóng hổi.", Image: "/images/menu/hau-nuong-pho-mai.jpg"),
            (Category: drinks, Name: "Trà đào cam sả", Price: 29000m, Description: "Trà đào thơm, cam sả thanh mát.", Image: "/images/menu/tra-dao-cam-sa.jpg"),
            (Category: drinks, Name: "Trà chanh mật ong", Price: 25000m, Description: "Trà chanh nhẹ vị, thêm mật ong dịu ngọt.", Image: "/images/menu/tra-chanh-mat-ong.jpg"),
            (Category: drinks, Name: "Nước cam tươi", Price: 35000m, Description: "Cam tươi vắt, vị chua ngọt tự nhiên.", Image: "/images/menu/nuoc-cam-tuoi.jpg"),
            (Category: drinks, Name: "Nước suối mát lạnh", Price: 12000m, Description: "Nước suối đóng chai dùng kèm đồ nướng.", Image: "/images/menu/nuoc-suoi.jpg"),
            (Category: desserts, Name: "Chè khúc bạch hạnh nhân", Price: 35000m, Description: "Khúc bạch mềm, hạnh nhân thơm và nước chè mát.", Image: "/images/menu/che-khuc-bach.jpg"),
            (Category: desserts, Name: "Bánh flan caramel", Price: 25000m, Description: "Flan mềm mịn, caramel thơm nhẹ.", Image: "/images/menu/banh-flan-caramel.jpg"),
            (Category: desserts, Name: "Trái cây theo mùa", Price: 39000m, Description: "Đĩa trái cây tươi theo mùa, nhẹ bụng sau bữa ăn.", Image: "/images/menu/trai-cay-theo-mua.jpg")
        };

        foreach (var item in menuItems)
        {
            await EnsureMenuItemAsync(db, item.Category.CategoryId, item.Name, item.Description, item.Price, item.Image, now);
        }

        var activeCategoryNames = new[] { "Lẩu", "Món nướng", "Đồ uống", "Tráng miệng" }
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var seededItemNames = menuItems
            .Select(item => item.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var category in await db.MenuCategories.ToListAsync())
        {
            if (!activeCategoryNames.Contains(category.CategoryName) && category.IsActive)
            {
                category.IsActive = false;
                category.UpdatedAt = now;
            }
        }

        foreach (var item in await db.MenuItems.ToListAsync())
        {
            if (!seededItemNames.Contains(item.ItemName) && item.IsActive)
            {
                item.IsActive = false;
                item.IsAvailable = false;
                item.UpdatedAt = now;
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task<MenuCategory> EnsureCategoryAsync(
        ApplicationDbContext db,
        string categoryName,
        int displayOrder,
        DateTime now)
    {
        var category = await db.MenuCategories.SingleOrDefaultAsync(x => x.CategoryName == categoryName);
        if (category == null)
        {
            category = new MenuCategory
            {
                CategoryName = categoryName,
                DisplayOrder = displayOrder,
                IsActive = true,
                CreatedAt = now
            };
            db.MenuCategories.Add(category);
            return category;
        }

        category.DisplayOrder = displayOrder;
        category.IsActive = true;
        category.IsDeleted = false;
        category.DeletedAt = null;
        category.UpdatedAt = now;
        return category;
    }

    private static async Task EnsureMenuItemAsync(
        ApplicationDbContext db,
        int categoryId,
        string itemName,
        string description,
        decimal price,
        string imageUrl,
        DateTime now)
    {
        var item = await db.MenuItems.SingleOrDefaultAsync(x => x.ItemName == itemName);
        if (item == null)
        {
            db.MenuItems.Add(new MenuItem
            {
                CategoryId = categoryId,
                ItemName = itemName,
                Description = description,
                Price = price,
                ImageUrl = imageUrl,
                IsActive = true,
                IsAvailable = true,
                CreatedAt = now
            });
            return;
        }

        item.CategoryId = categoryId;
        item.Description = description;
        item.Price = price;
        item.ImageUrl = imageUrl;
        item.IsActive = true;
        item.IsAvailable = true;
        item.IsDeleted = false;
        item.DeletedAt = null;
        item.UpdatedAt = now;
    }

}
