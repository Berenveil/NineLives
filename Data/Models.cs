using System.Globalization;
using System.Text.RegularExpressions;

// Данные, которые сайт отправляет при входе и регистрации.
class LoginForm
{
    public string? Login { get; set; }
    public string? Password { get; set; }
}

class StatusChange
{
    public int StatusId { get; set; }
}

// Одна позиция в корзине или поступлении товара.
class OrderItem
{
    public int ServiceId { get; set; }
    public int Quantity { get; set; }
}

class OrderForm
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Date { get; set; } = "";
    public string Time { get; set; } = "";
    public string? Comment { get; set; }
    public List<OrderItem> Items { get; set; } = new List<OrderItem>();

    public DateTime Pickup { get; private set; }
    public string CleanPhone { get; private set; } = "";

    // Возвращаем сообщение о первой ошибке. Если всё верно, возвращаем null.
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Trim().Length < 2 || Name.Trim().Length > 100)
            return "Введите имя от 2 до 100 символов.";

        CleanPhone = Regex.Replace(Phone ?? "", @"[\s()\-]", "");
        if (!Regex.IsMatch(CleanPhone, @"^(\+7|8)[0-9]{10}$"))
            return "Введите телефон в формате +7 (900) 000-00-00.";
        if (CleanPhone.StartsWith("8"))
            CleanPhone = "+7" + CleanPhone.Substring(1);

        var now = DateTime.UtcNow.AddHours(3);
        bool validDate = DateTime.TryParseExact(Date + " " + Time, "yyyy-MM-dd HH:mm",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime pickup);
        if (!validDate || pickup <= now)
            return "Выберите будущую дату и время по Москве.";
        if (pickup.Date > now.Date.AddDays(30))
            return "Самовывоз можно оформить максимум на 30 дней вперёд.";
        if (pickup.Hour < 10 || pickup.Hour >= 21)
            return "Самовывоз доступен с 10:00 до 21:00.";
        Pickup = pickup;

        if (Comment != null && Comment.Length > 500)
            return "В комментарии допустимо до 500 символов.";

        if (!ValidItems()) return "Проверьте товары и количество в заказе.";
        return null;
    }

    private bool ValidItems()
    {
        if (Items == null || Items.Count == 0 || Items.Count > 50) return false;

        var ids = new List<int>();
        foreach (var item in Items)
        {
            if (item == null || item.ServiceId <= 0) return false;
            if (item.Quantity < 1 || item.Quantity > 99) return false;
            if (ids.Contains(item.ServiceId)) return false;
            ids.Add(item.ServiceId);
        }
        return true;
    }
}
