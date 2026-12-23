using Microsoft.EntityFrameworkCore;

// В каждом методе db — открытый для текущего запроса контекст базы данных.
static class Crud
{
    // CREATE. Создаём заказ на каждую игру из корзины.
    public static List<int>? CreateOrders(AppDbContext db, OrderForm form, int clientId)
    {
        var orders = new List<Order>();
        var now = DateTime.UtcNow.AddHours(3);

        foreach (var item in form.Items.OrderBy(i => i.ServiceId))
        {
            var game = db.Services.FirstOrDefault(g => g.ServiceID == item.ServiceId);
            if (game == null || game.Stock < item.Quantity)
                return null;

            game.Stock -= item.Quantity;

            var order = new Order
            {
                ServiceID = item.ServiceId,
                Quantity = item.Quantity,
                ClientID = clientId,
                ClientName = form.Name.Trim(),
                ClientPhone = form.CleanPhone,
                OrderDate = form.Pickup,
                Comment = form.Comment?.Trim(),
                CreatedAt = now
            };
            db.Orders.Add(order);
            orders.Add(order);
        }

        // Сохраняем заказы и остатки вместе, когда проверена вся корзина.
        db.SaveChanges();

        var numbers = new List<int>();
        foreach (var order in orders)
            numbers.Add(order.OrderID);
        return numbers;
    }

    // READ. Include добавляет к заказу данные игры и название статуса.
    public static List<Order> ReadOrders(AppDbContext db, int? clientId)
    {
        var orders = db.Orders.Include(o => o.Service).Include(o => o.Status);

        // Администратор видит сначала старые заказы.
        if (clientId == null)
            return orders.OrderBy(o => o.CreatedAt).ThenBy(o => o.OrderID).ToList();

        // Покупатель видит только свои заказы, начиная с последнего.
        return orders.Where(o => o.ClientID == clientId)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.OrderID).ToList();
    }

    // UPDATE. Меняем статус выбранного заказа.
    public static bool UpdateStatus(AppDbContext db, int id, int statusId)
    {
        var order = db.Orders.FirstOrDefault(o => o.OrderID == id);
        if (order == null) return false;

        order.StatusID = statusId;
        db.SaveChanges();
        return true;
    }

    // DELETE. Удаляем запись заказа по номеру.
    public static bool DeleteOrder(AppDbContext db, int id)
    {
        var order = db.Orders.FirstOrDefault(o => o.OrderID == id);
        if (order == null) return false;

        db.Orders.Remove(order);
        db.SaveChanges();
        return true;
    }

    // Игры
    public static List<Service> ReadGames(AppDbContext db, int? categoryId)
    {
        var games = db.Services.Include(g => g.Category);
        if (categoryId == null)
            return games.OrderBy(g => g.ServiceID).ToList();

        return games.Where(g => g.CategoryID == categoryId).OrderBy(g => g.ServiceID).ToList();
    }

    public static bool UpdateStock(AppDbContext db, int id, int quantity)
    {
        var game = db.Services.FirstOrDefault(g => g.ServiceID == id);
        if (game == null || quantity < 1 || game.Stock > int.MaxValue - quantity)
            return false;

        game.Stock += quantity;
        db.SaveChanges();
        return true;
    }

    // Пользователи
    public static Client? ReadClient(AppDbContext db, string login)
    {
        return db.Clients.FirstOrDefault(c => c.Login == login);
    }

    public static bool CreateClient(AppDbContext db, Client client)
    {
        db.Clients.Add(client);
        try
        {
            db.SaveChanges();
            return true;
        }
        catch (DbUpdateException)
        {
            // В таблице не может быть двух пользователей с одним логином.
            if (db.Clients.Any(c => c.Login == client.Login)) return false;
            throw;
        }
    }
}
