using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Security.Claims;
using System.Threading.RateLimiting;

// Общие настройки ASP.NET. Правила магазина находятся в Data/Store.cs.
static class Access
{
    public static void Configure(IServiceCollection services, bool demo)
    {
        services.AddAuthentication("Cookie").AddCookie("Cookie", options =>
        {
            options.Cookie.Name = demo ? "NineLives.Demo" : "NineLives.Auth";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(4);

            // Окно входа открывает сам сайт, поэтому браузеру нужен код ответа.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = 401;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = 403;
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("admin", policy => policy.RequireRole("admin"));
            options.AddPolicy("customer", policy => policy.RequireRole("customer"));
        });

        // Ограничиваем число попыток входа и регистрации с одного адреса.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 12,
                    Window = TimeSpan.FromMinutes(1)
                }));
        });
    }

    // Запоминаем только номер, логин и роль пользователя.
    public static Task SignIn(HttpContext context, Client client)
    {
        var user = new ClaimsIdentity("Cookie");
        user.AddClaim(new Claim(ClaimTypes.NameIdentifier, client.ClientID.ToString()));
        user.AddClaim(new Claim(ClaimTypes.Name, client.Login));
        user.AddClaim(new Claim(ClaimTypes.Role, client.Role));
        return context.SignInAsync("Cookie", new ClaimsPrincipal(user));
    }

    public static int ClientId(HttpContext context)
    {
        return int.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    // Картинки, стили и скрипты нужны обеим ролям.
    public static async Task CheckPage(HttpContext context, RequestDelegate next)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/api") || path.StartsWithSegments("/images") ||
            path.StartsWithSegments("/fonts") || path.StartsWithSegments("/js") ||
            path.StartsWithSegments("/css"))
        {
            await next(context);
            return;
        }

        context.Response.Headers.CacheControl = "no-store";
        bool admin = context.User.IsInRole("admin");
        if (admin && path != "/admin.html")
            context.Response.Redirect("/admin.html");
        else if (!admin && path == "/admin.html")
            context.Response.Redirect("/#profile");
        else
            await next(context);
    }

    public static async Task CheckApi(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        var response = context.Response;
        response.Headers.CacheControl = "no-store";

        bool signingIn = request.Path.StartsWithSegments("/api/login") || request.Path.StartsWithSegments("/api/register");
        if (signingIn && context.User.Identity?.IsAuthenticated == true)
        {
            response.StatusCode = 409;
            await response.WriteAsJsonAsync(new { error = "Сначала выйдите из текущего аккаунта." });
            return;
        }

        if (context.User.IsInRole("admin") && request.Path.StartsWithSegments("/api/games"))
        {
            response.StatusCode = 403;
            return;
        }

        if (request.Method != "GET" && request.Headers["X-Nine-Lives"] != "1")
        {
            response.StatusCode = 403;
            return;
        }

        try
        {
            await next(context);
        }
        catch (DbUpdateConcurrencyException)
        {
            response.StatusCode = 409;
            await response.WriteAsJsonAsync(new { error = "Данные уже изменились. Обновите страницу и повторите попытку." });
        }
        catch (Exception error) when (error is DbException or DbUpdateException)
        {
            Console.Error.WriteLine(error.Message);
            response.StatusCode = 503;
            await response.WriteAsJsonAsync(new { error = "База данных недоступна. Проверьте подключение и запуск SQL Server." });
        }
    }
}
