using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Security;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Data;

/// <summary>
/// Инициализация базы данных: создание схемы и заполнение демонстрационными данными
/// при первом запуске приложения.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db, IPasswordHasher hasher, CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);

        if (await db.Users.AnyAsync(ct))
            return;

        var admin = CreateUser(hasher, "admin", "Admin123!", "Администратор",
            "admin@electronics.local", "+7 (900) 000-00-01", UserRole.Admin);
        var customer = CreateUser(hasher, "user", "User123!", "Петров Иван Сергеевич",
            "ivan.petrov@example.com", "+7 (900) 123-45-67", UserRole.Customer);

        admin.Address = "г. Москва, ул. Тверская, д. 1";
        customer.Address = "г. Москва, ул. Ленина, д. 10, кв. 25";

        db.Users.AddRange(admin, customer);

        var categories = new List<Category>
        {
            new() { Name = "Смартфоны", Description = "Мобильные телефоны и смартфоны ведущих производителей" },
            new() { Name = "Ноутбуки", Description = "Портативные компьютеры для работы, учёбы и игр" },
            new() { Name = "Планшеты", Description = "Планшетные компьютеры и аксессуары к ним" },
            new() { Name = "Наушники", Description = "Проводные и беспроводные наушники, гарнитуры" },
            new() { Name = "Телевизоры", Description = "Телевизоры Smart TV различных диагоналей" },
            new() { Name = "Умные часы", Description = "Смарт-часы и фитнес-браслеты" },
            new() { Name = "Комплектующие", Description = "Компоненты для сборки и модернизации ПК" }
        };

        db.Categories.AddRange(categories);
        await db.SaveChangesAsync(ct);

        var products = new List<Product>
        {
            new() { CategoryId = CategoryId(categories, "Смартфоны"), Name = "Смартфон Galaxy S24", Brand = "Samsung", Model = "SM-S921B", Price = 79990m, Stock = 15, Description = "6,2\" AMOLED, 8 ГБ ОЗУ, 256 ГБ, камера 50 Мп, Android 14" },
            new() { CategoryId = CategoryId(categories, "Смартфоны"), Name = "Смартфон iPhone 15", Brand = "Apple", Model = "A3090", Price = 89990m, Stock = 10, Description = "6,1\" Super Retina XDR, 128 ГБ, чип A16 Bionic, iOS 17" },
            new() { CategoryId = CategoryId(categories, "Смартфоны"), Name = "Смартфон Redmi Note 13", Brand = "Xiaomi", Model = "23124RA7EO", Price = 24990m, Stock = 32, Description = "6,67\" AMOLED 120 Гц, 8 ГБ ОЗУ, 256 ГБ, камера 108 Мп" },
            new() { CategoryId = CategoryId(categories, "Смартфоны"), Name = "Смартфон Pixel 8", Brand = "Google", Model = "GKWS6", Price = 64990m, Stock = 7, Description = "6,2\" OLED, 8 ГБ ОЗУ, 128 ГБ, камера 50 Мп, Android 14" },

            new() { CategoryId = CategoryId(categories, "Ноутбуки"), Name = "Ноутбук ThinkPad E16", Brand = "Lenovo", Model = "21JT0008RU", Price = 94990m, Stock = 8, Description = "16\" WUXGA, Ryzen 7 7730U, 16 ГБ, SSD 512 ГБ, Windows 11 Pro" },
            new() { CategoryId = CategoryId(categories, "Ноутбуки"), Name = "Ноутбук MacBook Air 13", Brand = "Apple", Model = "M2", Price = 119990m, Stock = 6, Description = "13,6\" Liquid Retina, Apple M2, 8 ГБ, SSD 256 ГБ, macOS" },
            new() { CategoryId = CategoryId(categories, "Ноутбуки"), Name = "Ноутбук Victus 15", Brand = "HP", Model = "15-fa1050nr", Price = 72990m, Stock = 12, Description = "15,6\" Full HD 144 Гц, Core i5-12500H, 16 ГБ, RTX 3050" },
            new() { CategoryId = CategoryId(categories, "Ноутбуки"), Name = "Ноутбук Aspire 5", Brand = "Acer", Model = "A515-58M", Price = 54990m, Stock = 14, Description = "15,6\" IPS, Core i5-13500H, 16 ГБ, SSD 512 ГБ" },

            new() { CategoryId = CategoryId(categories, "Планшеты"), Name = "Планшет iPad Air 11", Brand = "Apple", Model = "MUWC3", Price = 64990m, Stock = 9, Description = "11\" Liquid Retina, Apple M2, 128 ГБ, Wi-Fi" },
            new() { CategoryId = CategoryId(categories, "Планшеты"), Name = "Планшет Galaxy Tab S9 FE", Brand = "Samsung", Model = "SM-X510", Price = 44990m, Stock = 11, Description = "10,9\" TFT 90 Гц, Exynos 1380, 6 ГБ, 128 ГБ" },

            new() { CategoryId = CategoryId(categories, "Наушники"), Name = "Наушники WH-1000XM5", Brand = "Sony", Model = "WH-1000XM5", Price = 34990m, Stock = 18, Description = "Накладные, беспроводные, активное шумоподавление, 30 ч работы" },
            new() { CategoryId = CategoryId(categories, "Наушники"), Name = "Наушники AirPods Pro 2", Brand = "Apple", Model = "MTJV3", Price = 24990m, Stock = 22, Description = "TWS, активное шумоподавление, адаптивный звук, MagSafe" },
            new() { CategoryId = CategoryId(categories, "Наушники"), Name = "Гарнитура HyperX Cloud II", Brand = "HyperX", Model = "KHX-HSCP-RD", Price = 9990m, Stock = 25, Description = "Игровая гарнитура, 7.1, съёмный микрофон, USB" },

            new() { CategoryId = CategoryId(categories, "Телевизоры"), Name = "Телевизор QLED Q60D 55\"", Brand = "Samsung", Model = "QE55Q60DAU", Price = 74990m, Stock = 5, Description = "55\", 4K UHD, QLED, 60 Гц, Smart TV Tizen" },
            new() { CategoryId = CategoryId(categories, "Телевизоры"), Name = "Телевизор OLED evo C4 48\"", Brand = "LG", Model = "OLED48C4PUA", Price = 109990m, Stock = 3, Description = "48\", 4K UHD, OLED evo, 120 Гц, webOS 24" },

            new() { CategoryId = CategoryId(categories, "Умные часы"), Name = "Смарт-часы Watch 6 44 мм", Brand = "Samsung", Model = "SM-R940", Price = 24990m, Stock = 16, Description = "AMOLED 1,5\", Wear OS, ЭКГ, мониторинг сна" },
            new() { CategoryId = CategoryId(categories, "Умные часы"), Name = "Фитнес-браслет Mi Band 8", Brand = "Xiaomi", Model = "M2239B1", Price = 3990m, Stock = 40, Description = "AMOLED 1,62\", 16 дней автономной работы, 150+ режимов" },

            new() { CategoryId = CategoryId(categories, "Комплектующие"), Name = "Видеокарта RTX 4060 Ti", Brand = "MSI", Model = "VENTUS 2X", Price = 52990m, Stock = 6, Description = "8 ГБ GDDR6, PCIe 4.0, 128 бит, 3× DisplayPort" },
            new() { CategoryId = CategoryId(categories, "Комплектующие"), Name = "Процессор Ryzen 5 7600", Brand = "AMD", Model = "100-100001015BOX", Price = 23990m, Stock = 13, Description = "6 ядер, 12 потоков, 3,8–5,1 ГГц, AM5, Wraith Stealth" },
            new() { CategoryId = CategoryId(categories, "Комплектующие"), Name = "SSD 1 ТБ NVMe 990 PRO", Brand = "Samsung", Model = "MZ-V9P1T0BW", Price = 13990m, Stock = 20, Description = "PCIe 4.0, чтение 7450 МБ/с, запись 6900 МБ/с, M.2 2280" }
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync(ct);

        // Демонстрационный заказ, чтобы раздел «Заказы» не был пустым.
        var demoOrder = new Order
        {
            UserId = customer.Id,
            CreatedAt = DateTime.Now.AddDays(-3),
            Status = OrderStatus.Completed,
            DeliveryAddress = "г. Москва, ул. Ленина, д. 10, кв. 25",
            ContactPhone = customer.Phone,
            Comment = "Доставка после 18:00"
        };

        var demoProduct = products.First(p => p.Name.Contains("AirPods"));
        demoOrder.Items.Add(new OrderItem
        {
            ProductId = demoProduct.Id,
            ProductName = demoProduct.Name,
            UnitPrice = demoProduct.Price,
            Quantity = 1
        });
        demoOrder.Total = demoOrder.Items.Sum(i => i.Sum);
        demoProduct.Stock -= 1;

        db.Orders.Add(demoOrder);
        await db.SaveChangesAsync(ct);
        demoOrder.Number = $"ORD-{demoOrder.CreatedAt:yyyy}-{demoOrder.Id:D6}";
        await db.SaveChangesAsync(ct);
    }

    private static int CategoryId(List<Category> categories, string name) =>
        categories.First(c => c.Name == name).Id;

    private static User CreateUser(
        IPasswordHasher hasher, string login, string password, string fullName,
        string email, string phone, UserRole role)
    {
        var (hash, salt) = hasher.Hash(password);
        return new User
        {
            Login = login,
            PasswordHash = hash,
            PasswordSalt = salt,
            FullName = fullName,
            Email = email,
            Phone = phone,
            Role = role,
            CreatedAt = DateTime.Now
        };
    }
}
