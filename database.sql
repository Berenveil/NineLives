-- Nine Lives | MS SQL Server | учебная база
-- Выполните весь файл в SSMS. Повторный запуск сохраняет существующие таблицы.
USE master;
GO
IF DB_ID(N'NineLives') IS NULL
    EXEC(N'CREATE DATABASE [NineLives]');
GO
USE [NineLives];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() <> N'NineLives' THROW 50001, N'Не удалось открыть базу NineLives.', 1;
-- Обновление ранее созданной базы без сброса заказов и остатков.
IF OBJECT_ID(N'dbo.Services', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Services', N'Stock') IS NULL
    ALTER TABLE dbo.Services ADD Stock INT NOT NULL DEFAULT (15) CHECK (Stock >= 0);
IF EXISTS (SELECT 1 FROM sys.tables WHERE schema_id=SCHEMA_ID(N'dbo')
           AND name IN (N'Categories',N'Services',N'Statuses',N'Clients',N'Orders'))
BEGIN
    PRINT N'Таблицы уже существуют. Повторное заполнение не требуется.';
    RETURN;
END;
BEGIN TRY
BEGIN TRANSACTION;

CREATE TABLE dbo.Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL UNIQUE
);
CREATE TABLE dbo.Services (
    ServiceID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryID INT NOT NULL FOREIGN KEY REFERENCES dbo.Categories(CategoryID),
    Title NVARCHAR(150) NOT NULL UNIQUE,
    [Description] NVARCHAR(500) NULL,
    Price DECIMAL(10,2) NOT NULL CHECK (Price >= 0),
    ImageURL NVARCHAR(255) NULL,
    Stock INT NOT NULL DEFAULT (15) CHECK (Stock >= 0),
    MinPlayers INT NOT NULL CHECK (MinPlayers > 0),
    MaxPlayers INT NOT NULL,
    MinAge INT NOT NULL CHECK (MinAge >= 0),
    MinMinutes INT NOT NULL CHECK (MinMinutes > 0),
    MaxMinutes INT NULL,
    CHECK (MaxPlayers >= MinPlayers),
    CHECK (MaxMinutes IS NULL OR MaxMinutes >= MinMinutes)
);
CREATE TABLE dbo.Statuses (
    StatusID INT IDENTITY(1,1) PRIMARY KEY,
    StatusName NVARCHAR(50) NOT NULL UNIQUE
);
-- Допустимая пятая таблица для зарегистрированных клиентов.
-- Роль относится к сайту. Серверный логин SQL Server не создаётся.
CREATE TABLE dbo.Clients (
    ClientID INT IDENTITY(1,1) PRIMARY KEY,
    [Login] NVARCHAR(50) NOT NULL UNIQUE CHECK (LEN(LTRIM(RTRIM([Login]))) >= 3),
    PasswordSalt BINARY(16) NOT NULL,
    PasswordHash BINARY(32) NOT NULL,
    Iterations INT NOT NULL DEFAULT (600000) CHECK (Iterations >= 600000),
    [Role] VARCHAR(10) NOT NULL DEFAULT ('customer') CHECK ([Role] IN ('admin','customer')),
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
);
-- Новые заказы привязаны к вошедшему покупателю.
-- NULL сохранён для старых и демонстрационных записей.
CREATE TABLE dbo.Orders (
    OrderID INT IDENTITY(1,1) PRIMARY KEY,
    ServiceID INT NOT NULL FOREIGN KEY REFERENCES dbo.Services(ServiceID),
    StatusID INT NOT NULL DEFAULT (1) FOREIGN KEY REFERENCES dbo.Statuses(StatusID),
    ClientID INT NULL FOREIGN KEY REFERENCES dbo.Clients(ClientID),
    ClientName NVARCHAR(100) NOT NULL CHECK (LEN(LTRIM(RTRIM(ClientName))) > 0),
    ClientPhone VARCHAR(20) NOT NULL CHECK (LEN(ClientPhone)=12 AND LEFT(ClientPhone,2)='+7' AND SUBSTRING(ClientPhone,3,10) NOT LIKE '%[^0-9]%'),
    OrderDate DATETIME NOT NULL,
    [Comment] NVARCHAR(500) NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    Quantity INT NOT NULL DEFAULT (1) CHECK (Quantity > 0),
    CHECK (OrderDate >= CreatedAt)
);
CREATE INDEX IX_Services_Category ON dbo.Services(CategoryID,Price);
CREATE INDEX IX_Orders_Status ON dbo.Orders(StatusID,OrderDate);
CREATE INDEX IX_Orders_Client ON dbo.Orders(ClientID,CreatedAt);

INSERT INTO dbo.Statuses (StatusName) VALUES (N'Новый'),(N'В работе'),(N'Выполнен');
INSERT INTO dbo.Categories (CategoryName) VALUES (N'Семейные'),(N'Стратегии'),(N'Для компании'),(N'Детские');

-- PBKDF2-HMAC-SHA256, пароль в UTF-8. Только для локальной демонстрации.
INSERT INTO dbo.Clients ([Login], PasswordSalt, PasswordHash, [Role]) VALUES
(N'admin', 0x048a11896f88f32da789da1785233d9d, 0x4e464fcaada053ce6a96734d608daca4ab529646c404429504f2b1853cb5df00, 'admin'),
(N'anna', 0xde2824c0d7d8f0888ad968ff860ce9fb, 0xaf950ae715a6b784ca5b361ace801b61629d77d6c90380c10afea6f560f978ca, 'customer');

-- NULL у MaxMinutes означает, что известна только минимальная длительность.
INSERT INTO dbo.Services (CategoryID,Title,[Description],Price,ImageURL,MinPlayers,MaxPlayers,MinAge,MinMinutes,MaxMinutes) VALUES
(1,N'Каркассон',N'Собирайте города, дороги и монастыри из квадратных тайлов.',1990,N'/images/games/01.png',2,5,7,35,NULL),
(2,N'Эверделл',N'Постройте лесной город и подготовьтесь к смене сезонов.',6990,N'/images/games/02.png',1,4,10,40,80),
(2,N'Крылья',N'Заселяйте заповедники птицами и собирайте комбинации их способностей.',5990,N'/images/games/03.png',1,5,10,40,70),
(1,N'Остров кошек',N'Спасайте кошек и размещайте их на палубе корабля.',5490,N'/images/games/04.png',1,4,8,60,90),
(1,N'Лесные тайны',N'Исследуйте лес и раскрывайте его секреты.',1990,N'/images/games/05.png',2,4,10,20,30),
(1,N'Зельеварение',N'Собирайте ингредиенты и создавайте волшебные эликсиры.',3990,N'/images/games/06.png',2,4,9,20,NULL),
(3,N'Манчкин',N'Исследуйте подземелья, побеждайте монстров и доберитесь до десятого уровня.',1490,N'/images/games/07.png',3,6,12,30,NULL),
(2,N'Покорение марса',N'Меняйте климат Марса и развивайте свою корпорацию.',4990,N'/images/games/08.png',1,5,12,120,180),
(3,N'Бэнг!',N'Найдите союзников в карточной перестрелке на Диком Западе.',1490,N'/images/games/09.png',4,7,12,20,40),
(4,N'Спящие королевы',N'Разбудите королев и защитите их от соперников.',999,N'/images/games/10.png',2,5,7,10,15),
(3,N'Взрывные котята',N'Тяните карты и избегайте взрывных котят.',999,N'/images/games/11.png',2,5,10,15,NULL),
(2,N'Цитадели. Классика',N'Выбирайте тайные роли и стройте городские кварталы.',990,N'/images/games/12.png',2,7,10,30,60),
(3,N'Тайное послание',N'Используйте способности персонажей, чтобы доставить письмо принцессе.',799,N'/images/games/13.png',2,6,10,15,15),
(4,N'Коварный лис',N'Вместе соберите улики и вычислите похитителя пирога.',1990,N'/images/games/14.png',2,4,5,20,NULL),
(1,N'Лоскутное королевство',N'Соединяйте домино с разными ландшафтами в собственное королевство.',2990,N'/images/games/15.png',2,4,8,15,15),
(1,N'Город счастья',N'Стройте здания и делайте жителей города счастливее.',1490,N'/images/games/16.png',2,5,10,30,30),
(2,N'Древний ужас',N'Вместе расследуйте загадочные события и остановите Древнего.',5490,N'/images/games/17.png',1,8,13,120,240),
(3,N'Бункер',N'Обсудите навыки персонажей и решите, кто попадёт в убежище.',2990,N'/images/games/18.png',2,16,12,30,60),
(3,N'Находка для шпиона',N'Задавайте вопросы и вычислите шпиона среди игроков.',1490,N'/images/games/19.png',3,8,12,15,NULL),
(2,N'Таверны Тифенталя',N'Управляйте таверной, нанимайте персонал и привлекайте гостей.',3490,N'/images/games/20.png',2,4,18,60,NULL),
(1,N'Котики',N'Соберите лоскутное одеяло, которое понравится котикам.',2990,N'/images/games/21.png',1,4,13,30,40);

DECLARE @Today DATETIME = CONVERT(DATE, GETDATE());
INSERT INTO dbo.Orders (ServiceID, StatusID, ClientID, ClientName, ClientPhone, OrderDate, [Comment], CreatedAt, Quantity) VALUES
(2,3,NULL,N'Павел Котов','+79000000005',DATEADD(HOUR,-13,@Today),NULL,DATEADD(DAY,-4,@Today),1),
(3,3,NULL,N'Алиса Волкова','+79000000004',DATEADD(HOUR,-8,@Today),N'Подарочная упаковка',DATEADD(DAY,-3,@Today),1),
(6,2,NULL,N'Иван Белов','+79000000003',DATEADD(HOUR,36,@Today),NULL,DATEADD(DAY,-2,@Today),1),
(4,2,NULL,N'Мария Орлова','+79000000002',DATEADD(HOUR,43,@Today),N'Позвонить перед выдачей',DATEADD(DAY,-1,@Today),1),
(1,1,NULL,N'Илья Соколов','+79000000001',DATEADD(HOUR,63,@Today),NULL,@Today,1),
(11,1,2,N'Анна Смирнова','+79000000000',DATEADD(MINUTE,3990,@Today),N'Упаковать отдельно',@Today,2);

COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
/*
-- Панель администратора
SELECT o.OrderID, o.ClientName, o.ClientPhone, s.Title, o.Quantity,
       s.Price * o.Quantity AS Total, o.OrderDate, st.StatusName, o.[Comment], o.CreatedAt
FROM dbo.Orders AS o
INNER JOIN dbo.Services AS s ON s.ServiceID = o.ServiceID
INNER JOIN dbo.Statuses AS st ON st.StatusID = o.StatusID
ORDER BY o.CreatedAt ASC, o.OrderID ASC;

-- Каталог по категории
DECLARE @CategoryID INT = 1;
SELECT s.*, c.CategoryName FROM dbo.Services AS s
INNER JOIN dbo.Categories AS c ON c.CategoryID = s.CategoryID
WHERE s.CategoryID = @CategoryID ORDER BY s.Title;

-- Подборка для одного игрока
SELECT Title, Price, ImageURL FROM dbo.Services WHERE MinPlayers = 1;

-- Пример смены статуса администратором
UPDATE dbo.Orders SET StatusID = 2 WHERE OrderID = 6 AND StatusID = 1;

-- Удаление подтверждённого администратором заказа по его номеру.
-- Укажите номер учебного заказа вместо NULL.
DECLARE @OrderID INT = NULL;
DELETE FROM dbo.Orders WHERE OrderID = @OrderID;

-- Поступление пяти экземпляров игры
UPDATE dbo.Services SET Stock = Stock + 5 WHERE ServiceID = 1;

-- Для входа сервер получает хеш и сверяет пароль на своей стороне.
SELECT ClientID, [Role], PasswordSalt, PasswordHash, Iterations
FROM dbo.Clients WHERE [Login] = N'admin';
*/
