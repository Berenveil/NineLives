using Microsoft.EntityFrameworkCore;

class AppDbContext(IConfiguration config) : DbContext
{
    public DbSet<Category> Categories { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<Status> Statuses { get; set; }
    public DbSet<Client> Clients { get; set; }
    public DbSet<Order> Orders { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (config.GetValue<bool>("Demo"))
            options.UseSqlite("Data Source=.local/demo.db;Foreign Keys=True");
        else
            options.UseSqlServer(config.GetConnectionString("NineLives"));
    }

    // Ограничения из database.sql для создания новой базы через EnsureCreated().
    protected override void OnModelCreating(ModelBuilder model)
    {
        var games = model.Entity<Service>();
        games.Property(g => g.Stock).HasDefaultValue(15);
        games.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Price", "Price >= 0");
            table.HasCheckConstraint("CK_Stock", "Stock >= 0");
            table.HasCheckConstraint("CK_Players", "MinPlayers > 0 AND MaxPlayers >= MinPlayers");
            table.HasCheckConstraint("CK_Age", "MinAge >= 0");
            table.HasCheckConstraint("CK_Minutes", "MinMinutes > 0 AND (MaxMinutes IS NULL OR MaxMinutes >= MinMinutes)");
        });

        var clients = model.Entity<Client>();
        clients.Property(c => c.Iterations).HasDefaultValue(600000);
        clients.Property(c => c.Role).HasDefaultValue("customer");
        clients.Property(c => c.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        clients.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Role", "[Role] IN ('admin', 'customer')");
            table.HasCheckConstraint("CK_Iterations", "Iterations >= 600000");
        });

        var orders = model.Entity<Order>();
        orders.Property(o => o.StatusID).HasDefaultValue(1);
        orders.Property(o => o.Quantity).HasDefaultValue(1);
        orders.Property(o => o.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        orders.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Quantity", "Quantity > 0");
            table.HasCheckConstraint("CK_Pickup", "OrderDate >= CreatedAt");
        });

        if (Database.IsSqlServer())
        {
            clients.ToTable(t => t.HasCheckConstraint("CK_Login", "LEN(LTRIM(RTRIM([Login]))) >= 3"));
            orders.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Name", "LEN(LTRIM(RTRIM(ClientName))) > 0");
                t.HasCheckConstraint("CK_Phone", "LEN(ClientPhone)=12 AND LEFT(ClientPhone,2)='+7' AND SUBSTRING(ClientPhone,3,10) NOT LIKE '%[^0-9]%'");
            });
        }
        else
            clients.Property(c => c.Login).UseCollation("NOCASE");
    }
}
