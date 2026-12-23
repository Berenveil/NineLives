using Microsoft.AspNetCore.Authentication;
using System.Security.Cryptography;

static class Account
{
    public static IResult Current(HttpContext context)
    {
        return Results.Ok(new
        {
            login = context.User.Identity?.Name,
            admin = context.User.IsInRole("admin")
        });
    }

    public static IResult Register(LoginForm form, AppDbContext db)
    {
        string login = form.Login?.Trim() ?? "";
        if (!ValidLogin(login))
            return Results.BadRequest(new { error = "Логин от 3 до 50 символов. Используйте буквы, цифры, точку, дефис или подчёркивание." });

        string password = form.Password ?? "";
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 128)
            return Results.BadRequest(new { error = "Пароль должен содержать от 8 до 128 символов." });

        var client = NewClient(login, password);
        if (!Crud.CreateClient(db, client))
            return Results.Conflict(new { error = "Этот логин уже занят." });

        return Results.Ok();
    }

    public static async Task<IResult> Login(LoginForm form, AppDbContext db, HttpContext context)
    {
        string login = form.Login ?? "";
        string password = form.Password ?? "";
        if (login == "" || login.Length > 50 || password == "" || password.Length > 128)
            return Results.BadRequest(new { error = "Заполните логин и пароль." });

        login = login.Trim();
        var client = Crud.ReadClient(db, login);
        if (client == null || !CorrectPassword(client, password))
            return Results.Json(new { error = "Неверный логин или пароль." }, statusCode: 401);

        await Access.SignIn(context, client);
        return Results.Ok(new { login = client.Login, admin = client.Role == "admin" });
    }

    public static Task Logout(HttpContext context)
    {
        return context.SignOutAsync("Cookie");
    }

    private static bool ValidLogin(string login)
    {
        if (login.Length < 3 || login.Length > 50) return false;

        foreach (char symbol in login)
        {
            if (!char.IsLetter(symbol) && !char.IsAsciiDigit(symbol) && !"._-".Contains(symbol))
                return false;
        }
        return true;
    }

    // В базу записываем хеш пароля. Эти же методы используются для учебных аккаунтов.
    public static Client NewClient(string login, string password)
    {
        var client = new Client { Login = login };
        client.PasswordSalt = RandomNumberGenerator.GetBytes(16);
        client.PasswordHash = HashPassword(password, client);
        return client;
    }

    private static bool CorrectPassword(Client client, string password)
    {
        byte[] hash = HashPassword(password, client);
        return CryptographicOperations.FixedTimeEquals(hash, client.PasswordHash);
    }

    private static byte[] HashPassword(string password, Client client)
    {
        return Rfc2898DeriveBytes.Pbkdf2(password, client.PasswordSalt,
            client.Iterations, HashAlgorithmName.SHA256, 32);
    }
}
