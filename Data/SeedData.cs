// Учебные данные для первого запуска. Существующую базу не перезаполняем.
static class SeedData
{
    public static void Fill(AppDbContext db)
    {
        if (db.Categories.Any()) return;

        using var transaction = db.Database.BeginTransaction();
        db.Statuses.Add(new Status { StatusName = "Новый" });
        db.Statuses.Add(new Status { StatusName = "В работе" });
        db.Statuses.Add(new Status { StatusName = "Выполнен" });

        db.Categories.Add(new Category { CategoryName = "Семейные" });
        db.Categories.Add(new Category { CategoryName = "Стратегии" });
        db.Categories.Add(new Category { CategoryName = "Для компании" });
        db.Categories.Add(new Category { CategoryName = "Детские" });

        var admin = Account.NewClient("admin", "1234");
        admin.Role = "admin";
        var anna = Account.NewClient("anna", "NineLivesDemo!26");
        db.Clients.Add(admin);
        db.Clients.Add(anna);
        db.SaveChanges();

        AddGames(db);
        db.SaveChanges();

        AddOrders(db, anna.ClientID);
        db.SaveChanges();
        transaction.Commit();
    }

    private static void AddGames(AppDbContext db)
    {
        db.Services.Add(new Service
        {
            Title = "Каркассон", CategoryID = 1, Price = 1990, ImageURL = "/images/games/01.png",
            Description = "Собирайте города, дороги и монастыри из квадратных тайлов.",
            MinPlayers = 2, MaxPlayers = 5, MinAge = 7, MinMinutes = 35
        });
        db.Services.Add(new Service
        {
            Title = "Эверделл", CategoryID = 2, Price = 6990, ImageURL = "/images/games/02.png",
            Description = "Постройте лесной город и подготовьтесь к смене сезонов.",
            MinPlayers = 1, MaxPlayers = 4, MinAge = 10, MinMinutes = 40, MaxMinutes = 80
        });
        db.Services.Add(new Service
        {
            Title = "Крылья", CategoryID = 2, Price = 5990, ImageURL = "/images/games/03.png",
            Description = "Заселяйте заповедники птицами и собирайте комбинации их способностей.",
            MinPlayers = 1, MaxPlayers = 5, MinAge = 10, MinMinutes = 40, MaxMinutes = 70
        });
        db.Services.Add(new Service
        {
            Title = "Остров кошек", CategoryID = 1, Price = 5490, ImageURL = "/images/games/04.png",
            Description = "Спасайте кошек и размещайте их на палубе корабля.",
            MinPlayers = 1, MaxPlayers = 4, MinAge = 8, MinMinutes = 60, MaxMinutes = 90
        });
        db.Services.Add(new Service
        {
            Title = "Лесные тайны", CategoryID = 1, Price = 1990, ImageURL = "/images/games/05.png",
            Description = "Исследуйте лес и раскрывайте его секреты.",
            MinPlayers = 2, MaxPlayers = 4, MinAge = 10, MinMinutes = 20, MaxMinutes = 30
        });
        db.Services.Add(new Service
        {
            Title = "Зельеварение", CategoryID = 1, Price = 3990, ImageURL = "/images/games/06.png",
            Description = "Собирайте ингредиенты и создавайте волшебные эликсиры.",
            MinPlayers = 2, MaxPlayers = 4, MinAge = 9, MinMinutes = 20
        });
        db.Services.Add(new Service
        {
            Title = "Манчкин", CategoryID = 3, Price = 1490, ImageURL = "/images/games/07.png",
            Description = "Исследуйте подземелья, побеждайте монстров и доберитесь до десятого уровня.",
            MinPlayers = 3, MaxPlayers = 6, MinAge = 12, MinMinutes = 30
        });
        db.Services.Add(new Service
        {
            Title = "Покорение марса", CategoryID = 2, Price = 4990, ImageURL = "/images/games/08.png",
            Description = "Меняйте климат Марса и развивайте свою корпорацию.",
            MinPlayers = 1, MaxPlayers = 5, MinAge = 12, MinMinutes = 120, MaxMinutes = 180
        });
        db.Services.Add(new Service
        {
            Title = "Бэнг!", CategoryID = 3, Price = 1490, ImageURL = "/images/games/09.png",
            Description = "Найдите союзников в карточной перестрелке на Диком Западе.",
            MinPlayers = 4, MaxPlayers = 7, MinAge = 12, MinMinutes = 20, MaxMinutes = 40
        });
        db.Services.Add(new Service
        {
            Title = "Спящие королевы", CategoryID = 4, Price = 999, ImageURL = "/images/games/10.png",
            Description = "Разбудите королев и защитите их от соперников.",
            MinPlayers = 2, MaxPlayers = 5, MinAge = 7, MinMinutes = 10, MaxMinutes = 15
        });
        db.Services.Add(new Service
        {
            Title = "Взрывные котята", CategoryID = 3, Price = 999, ImageURL = "/images/games/11.png",
            Description = "Тяните карты и избегайте взрывных котят.",
            MinPlayers = 2, MaxPlayers = 5, MinAge = 10, MinMinutes = 15
        });
        db.Services.Add(new Service
        {
            Title = "Цитадели. Классика", CategoryID = 2, Price = 990, ImageURL = "/images/games/12.png",
            Description = "Выбирайте тайные роли и стройте городские кварталы.",
            MinPlayers = 2, MaxPlayers = 7, MinAge = 10, MinMinutes = 30, MaxMinutes = 60
        });
        db.Services.Add(new Service
        {
            Title = "Тайное послание", CategoryID = 3, Price = 799, ImageURL = "/images/games/13.png",
            Description = "Используйте способности персонажей, чтобы доставить письмо принцессе.",
            MinPlayers = 2, MaxPlayers = 6, MinAge = 10, MinMinutes = 15, MaxMinutes = 15
        });
        db.Services.Add(new Service
        {
            Title = "Коварный лис", CategoryID = 4, Price = 1990, ImageURL = "/images/games/14.png",
            Description = "Вместе соберите улики и вычислите похитителя пирога.",
            MinPlayers = 2, MaxPlayers = 4, MinAge = 5, MinMinutes = 20
        });
        db.Services.Add(new Service
        {
            Title = "Лоскутное королевство", CategoryID = 1, Price = 2990, ImageURL = "/images/games/15.png",
            Description = "Соединяйте домино с разными ландшафтами в собственное королевство.",
            MinPlayers = 2, MaxPlayers = 4, MinAge = 8, MinMinutes = 15, MaxMinutes = 15
        });
        db.Services.Add(new Service
        {
            Title = "Город счастья", CategoryID = 1, Price = 1490, ImageURL = "/images/games/16.png",
            Description = "Стройте здания и делайте жителей города счастливее.",
            MinPlayers = 2, MaxPlayers = 5, MinAge = 10, MinMinutes = 30, MaxMinutes = 30
        });
        db.Services.Add(new Service
        {
            Title = "Древний ужас", CategoryID = 2, Price = 5490, ImageURL = "/images/games/17.png",
            Description = "Вместе расследуйте загадочные события и остановите Древнего.",
            MinPlayers = 1, MaxPlayers = 8, MinAge = 13, MinMinutes = 120, MaxMinutes = 240
        });
        db.Services.Add(new Service
        {
            Title = "Бункер", CategoryID = 3, Price = 2990, ImageURL = "/images/games/18.png",
            Description = "Обсудите навыки персонажей и решите, кто попадёт в убежище.",
            MinPlayers = 2, MaxPlayers = 16, MinAge = 12, MinMinutes = 30, MaxMinutes = 60
        });
        db.Services.Add(new Service
        {
            Title = "Находка для шпиона", CategoryID = 3, Price = 1490, ImageURL = "/images/games/19.png",
            Description = "Задавайте вопросы и вычислите шпиона среди игроков.",
            MinPlayers = 3, MaxPlayers = 8, MinAge = 12, MinMinutes = 15
        });
        db.Services.Add(new Service
        {
            Title = "Таверны Тифенталя", CategoryID = 2, Price = 3490, ImageURL = "/images/games/20.png",
            Description = "Управляйте таверной, нанимайте персонал и привлекайте гостей.",
            MinPlayers = 2, MaxPlayers = 4, MinAge = 18, MinMinutes = 60
        });
        db.Services.Add(new Service
        {
            Title = "Котики", CategoryID = 1, Price = 2990, ImageURL = "/images/games/21.png",
            Description = "Соберите лоскутное одеяло, которое понравится котикам.",
            MinPlayers = 1, MaxPlayers = 4, MinAge = 13, MinMinutes = 30, MaxMinutes = 40
        });
    }

    private static void AddOrders(AppDbContext db, int annaId)
    {
        var today = DateTime.UtcNow.AddHours(3).Date;
        db.Orders.Add(new Order
        {
            ServiceID = 2, StatusID = 3, Quantity = 1,
            ClientName = "Павел Котов", ClientPhone = "+79000000005",
            CreatedAt = today.AddDays(-4), OrderDate = today.AddHours(-13)
        });
        db.Orders.Add(new Order
        {
            ServiceID = 3, StatusID = 3, Quantity = 1,
            ClientName = "Алиса Волкова", ClientPhone = "+79000000004", Comment = "Подарочная упаковка",
            CreatedAt = today.AddDays(-3), OrderDate = today.AddHours(-8)
        });
        db.Orders.Add(new Order
        {
            ServiceID = 6, StatusID = 2, Quantity = 1,
            ClientName = "Иван Белов", ClientPhone = "+79000000003",
            CreatedAt = today.AddDays(-2), OrderDate = today.AddHours(36)
        });
        db.Orders.Add(new Order
        {
            ServiceID = 4, StatusID = 2, Quantity = 1,
            ClientName = "Мария Орлова", ClientPhone = "+79000000002", Comment = "Позвонить перед выдачей",
            CreatedAt = today.AddDays(-1), OrderDate = today.AddHours(43)
        });
        db.Orders.Add(new Order
        {
            ServiceID = 1, StatusID = 1, Quantity = 1,
            ClientName = "Илья Соколов", ClientPhone = "+79000000001",
            CreatedAt = today, OrderDate = today.AddHours(63)
        });
        db.Orders.Add(new Order
        {
            ServiceID = 11, StatusID = 1, Quantity = 2, ClientID = annaId,
            ClientName = "Анна Смирнова", ClientPhone = "+79000000000", Comment = "Упаковать отдельно",
            CreatedAt = today, OrderDate = today.AddHours(66.5)
        });
    }
}
