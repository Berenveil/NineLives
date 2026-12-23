var builder = WebApplication.CreateBuilder(args);
bool demo = builder.Configuration.GetValue<bool>("Demo");
bool createDatabase = args.Contains("--init");

// Создаём учебные таблицы и заполняем их при первом запуске.
if (demo || createDatabase)
{
    if (demo) Directory.CreateDirectory(".local");
    using var db = new AppDbContext(builder.Configuration);
    db.Database.EnsureCreated();
    SeedData.Fill(db);
}

if (createDatabase)
{
    Console.WriteLine("Готово. Запустите сайт командой dotnet run.");
    return;
}

// Запускаем сайт. Для каждого запроса создаётся свой AppDbContext.
builder.Services.AddScoped<AppDbContext>();
Access.Configure(builder.Services, demo);
var app = builder.Build();
app.UseAuthentication();
app.Use(Access.CheckPage);
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthorization();
app.Use(Access.CheckApi);

// Каталог и вход
app.MapGet("/api/games", Store.Games);
app.MapGet("/api/me", Account.Current);
app.MapPost("/api/register", Account.Register).RequireRateLimiting("auth");
app.MapPost("/api/login", Account.Login).RequireRateLimiting("auth");
app.MapPost("/api/logout", Account.Logout);

// Покупатель
app.MapPost("/api/orders", Store.PlaceOrder).RequireAuthorization("customer");
app.MapGet("/api/my-orders", Store.MyOrders).RequireAuthorization("customer");

// Администратор
app.MapGet("/api/admin/orders", Store.AllOrders).RequireAuthorization("admin");
app.MapPut("/api/admin/orders/{id:int}", Store.UpdateStatus).RequireAuthorization("admin");
app.MapDelete("/api/admin/orders/{id:int}", Store.DeleteOrder).RequireAuthorization("admin");
app.MapGet("/api/admin/games", Store.Games).RequireAuthorization("admin");
app.MapPost("/api/admin/stock", Store.Restock).RequireAuthorization("admin");

Console.WriteLine(demo ? "Демонстрационная база SQLite" : "База MS SQL Server");
app.Run();
