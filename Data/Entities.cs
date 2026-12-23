using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

// Один объект соответствует одной строке таблицы.
[Index(nameof(CategoryName), IsUnique = true)]
class Category
{
    public int CategoryID { get; set; }
    [MaxLength(100)] public string CategoryName { get; set; } = "";
}

// В задании таблица с играми называется Services.
[Index(nameof(Title), IsUnique = true)]
[Index(nameof(CategoryID), nameof(Price))]
class Service
{
    public int ServiceID { get; set; }
    public int CategoryID { get; set; }
    [MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    [Precision(10, 2)] public decimal Price { get; set; }
    [MaxLength(255)] public string? ImageURL { get; set; }
    // Если другой покупатель уже изменил остаток, EF отменит всю покупку.
    [ConcurrencyCheck]
    public int Stock { get; set; } = 15;
    public int MinPlayers { get; set; }
    public int MaxPlayers { get; set; }
    public int MinAge { get; set; }
    public int MinMinutes { get; set; }
    public int? MaxMinutes { get; set; }

    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Category Category { get; set; } = null!;
}

[Index(nameof(StatusName), IsUnique = true)]
class Status
{
    public int StatusID { get; set; }
    [MaxLength(50)] public string StatusName { get; set; } = "";
}

[Index(nameof(Login), IsUnique = true)]
class Client
{
    public int ClientID { get; set; }
    [MaxLength(50)] public string Login { get; set; } = "";
    [Column(TypeName = "binary(16)")] public byte[] PasswordSalt { get; set; } = [];
    [Column(TypeName = "binary(32)")] public byte[] PasswordHash { get; set; } = [];
    public int Iterations { get; set; } = 600000;
    [Column(TypeName = "varchar(10)")] public string Role { get; set; } = "customer";
    [Column(TypeName = "datetime")] public DateTime CreatedAt { get; set; }
}

[Index(nameof(StatusID), nameof(OrderDate))]
[Index(nameof(ClientID), nameof(CreatedAt))]
class Order
{
    public int OrderID { get; set; }
    public int ServiceID { get; set; }
    public int StatusID { get; set; } = 1;
    public int? ClientID { get; set; }
    [MaxLength(100)] public string ClientName { get; set; } = "";
    [Column(TypeName = "varchar(20)")] public string ClientPhone { get; set; } = "";
    [Column(TypeName = "datetime")] public DateTime OrderDate { get; set; }
    [MaxLength(500)] public string? Comment { get; set; }
    [Column(TypeName = "datetime")] public DateTime CreatedAt { get; set; }
    public int Quantity { get; set; } = 1;

    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Service Service { get; set; } = null!;
    [DeleteBehavior(DeleteBehavior.NoAction)]
    public Status Status { get; set; } = null!;
    public Client? Client { get; set; }
}
