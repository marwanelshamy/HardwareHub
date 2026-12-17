using HardwareHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace HardwareHub.Data
{
    public static class AppDbInitializer
    {
        public static async Task SeedAsync(IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // 1. Roles
            string[] roles = { "Admin", "Customer" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2. First admin user
            const string adminEmail = "admin@hardwarehub.com";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Store Admin",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, "Admin@12345");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            // 3. Categories (parent with children, linked by object, not by hard-coded IDs)
            if (!await context.Categories.AnyAsync())
            {
                var microcontrollers = new Category
                {
                    NameEn = "Microcontrollers",
                    NameAr = "المتحكمات الدقيقة",
                    Slug = "microcontrollers",
                    Children = new List<Category>
                    {
                        new Category
                        {
                            NameEn = "ESP32 Boards",
                            NameAr = "لوحات ESP32",
                            Slug = "esp32-boards"
                        }
                    }
                };

                var sensors = new Category
                {
                    NameEn = "Sensors",
                    NameAr = "الحساسات",
                    Slug = "sensors",
                    Children = new List<Category>
                    {
                        new Category
                        {
                            NameEn = "Motion Sensors",
                            NameAr = "حساسات الحركة",
                            Slug = "motion-sensors"
                        }
                    }
                };

                await context.Categories.AddRangeAsync(microcontrollers, sensors);
                await context.SaveChangesAsync();
            }

            // 4. Brands
            if (!await context.Brands.AnyAsync())
            {
                await context.Brands.AddRangeAsync(
                    new Brand { Name = "Espressif" },
                    new Brand { Name = "InvenSense" },
                    new Brand { Name = "Arduino" }
                );
                await context.SaveChangesAsync();
            }

            // 5. Products (linked by looking up the category/brand, not by hard-coded IDs)
            if (!await context.Products.AnyAsync())
            {
                var esp32Category = await context.Categories.FirstAsync(c => c.Slug == "esp32-boards");
                var motionCategory = await context.Categories.FirstAsync(c => c.Slug == "motion-sensors");
                var espressif = await context.Brands.FirstAsync(b => b.Name == "Espressif");
                var invensense = await context.Brands.FirstAsync(b => b.Name == "InvenSense");

                await context.Products.AddRangeAsync(
                    new Product
                    {
                        NameEn = "ESP32 DevKit V1",
                        NameAr = "لوحة ESP32 DevKit V1",
                        Slug = "esp32-devkit-v1",
                        Sku = "ESP32-DEVKIT-V1",
                        DescriptionEn = "Wi-Fi and Bluetooth development board with a dual-core processor.",
                        DescriptionAr = "لوحة تطوير بواي فاي وبلوتوث ومعالج ثنائي النواة.",
                        Price = 350m,
                        StockQuantity = 25,
                        Category = esp32Category,
                        Brand = espressif
                    },
                    new Product
                    {
                        NameEn = "MPU6050 Accelerometer and Gyroscope",
                        NameAr = "حساس MPU6050 للتسارع والجيروسكوب",
                        Slug = "mpu6050-imu",
                        Sku = "MPU6050-GY521",
                        DescriptionEn = "6-axis motion sensor module with I2C interface.",
                        DescriptionAr = "موديول حساس حركة بست محاور وواجهة I2C.",
                        Price = 120m,
                        StockQuantity = 40,
                        Category = motionCategory,
                        Brand = invensense
                    }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}