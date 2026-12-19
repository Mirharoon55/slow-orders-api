-- The schema as it is often found in production: primary and foreign keys exist,
-- but nobody added indexes for the foreign keys. SQL Server does not create them for you.
CREATE TABLE dbo.Customers (
    Id   int IDENTITY NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
    Name nvarchar(100) NOT NULL
);
CREATE TABLE dbo.Products (
    Id    int IDENTITY NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Name  nvarchar(100) NOT NULL,
    Price decimal(10,2) NOT NULL
);
CREATE TABLE dbo.Orders (
    Id         int IDENTITY NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerId int NOT NULL CONSTRAINT FK_Orders_Customers REFERENCES dbo.Customers(Id),
    CreatedAt  datetime2(0) NOT NULL,
    Status     varchar(20) NOT NULL
);
CREATE TABLE dbo.OrderLines (
    Id        int IDENTITY NOT NULL CONSTRAINT PK_OrderLines PRIMARY KEY,
    OrderId   int NOT NULL CONSTRAINT FK_OrderLines_Orders REFERENCES dbo.Orders(Id),
    ProductId int NOT NULL CONSTRAINT FK_OrderLines_Products REFERENCES dbo.Products(Id),
    Quantity  int NOT NULL,
    UnitPrice decimal(10,2) NOT NULL
);
