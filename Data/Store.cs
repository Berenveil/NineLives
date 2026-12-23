// Сайт получает данные из форм, а за работу с таблицами отвечает Crud.cs.
static class Store
{
    public static IResult PlaceOrder(OrderForm form, AppDbContext db, HttpContext context)
    {
        string? error = form.Validate();
        if (error != null) return Results.BadRequest(new { error });

        int clientId = Access.ClientId(context);
        var numbers = Crud.CreateOrders(db, form, clientId);
        if (numbers == null)
            return Results.Conflict(new { error = "Недостаточно товара. Проверьте остатки в корзине." });

        return Results.Ok(new { numbers });
    }

    public static IResult UpdateStatus(int id, StatusChange form, AppDbContext db)
    {
        if (form.StatusId < 1 || form.StatusId > 3)
            return Results.BadRequest(new { error = "Выберите статус." });

        if (!Crud.UpdateStatus(db, id, form.StatusId)) return Results.NotFound();
        return Results.Ok();
    }

    public static IResult DeleteOrder(int id, AppDbContext db)
    {
        if (!Crud.DeleteOrder(db, id))
            return Results.NotFound(new { error = "Заказ уже удалён или не найден." });

        return Results.Ok();
    }

    public static IResult Restock(OrderItem item, AppDbContext db)
    {
        if (item.Quantity < 1)
            return Results.BadRequest(new { error = "Количество должно быть целым числом больше нуля." });

        if (!Crud.UpdateStock(db, item.ServiceId, item.Quantity))
            return Results.BadRequest(new { error = "Проверьте выбранную игру и количество." });

        return Results.Ok();
    }

    public static IResult MyOrders(AppDbContext db, HttpContext context)
    {
        int clientId = Access.ClientId(context);
        return ShowOrders(Crud.ReadOrders(db, clientId));
    }

    public static IResult AllOrders(AppDbContext db)
    {
        return ShowOrders(Crud.ReadOrders(db, null));
    }

    // Выбираем только те поля, которые нужны для отображения на странице.
    private static IResult ShowOrders(List<Order> orders)
    {
        var list = orders.Select(order => new
        {
            id = order.OrderID,
            order.Service.Title,
            image = order.Service.ImageURL ?? "",
            name = order.ClientName,
            phone = order.ClientPhone,
            pickup = order.OrderDate.ToString("dd.MM.yyyy HH:mm"),
            comment = order.Comment ?? "",
            order.Quantity,
            total = order.Service.Price * order.Quantity,
            status = order.Status.StatusName,
            statusId = order.StatusID
        });
        return Results.Ok(list);
    }

    public static IResult Games(AppDbContext db, int? categoryId = null)
    {
        var games = Crud.ReadGames(db, categoryId);
        var list = games.Select(game => new
        {
            id = game.ServiceID,
            game.Title,
            game.Price,
            game.Stock,
            image = game.ImageURL ?? "",
            description = game.Description ?? "",
            categoryId = game.CategoryID,
            category = game.Category.CategoryName,
            game.MinAge,
            game.MinPlayers,
            game.MaxPlayers,
            game.MinMinutes,
            game.MaxMinutes
        });
        return Results.Ok(list);
    }
}
