-- Deterministic data: the same @Customers/@Orders always give the same rows, so runs can be compared.
-- Uses a numbers table instead of GENERATE_SERIES, so it also runs on SQL Server 2019 and older.
SET NOCOUNT ON;
CREATE TABLE #Numbers (N int NOT NULL PRIMARY KEY);
WITH Ten AS (SELECT v FROM (VALUES (0),(0),(0),(0),(0),(0),(0),(0),(0),(0)) t(v))
INSERT #Numbers (N)
SELECT TOP (CASE WHEN @Orders > 1000 THEN @Orders ELSE 1000 END) ROW_NUMBER() OVER (ORDER BY (SELECT NULL))
FROM Ten a, Ten b, Ten c, Ten d, Ten e, Ten f;

INSERT dbo.Customers (Name)
SELECT CONCAT('Customer ', N) FROM #Numbers WHERE N <= @Customers ORDER BY N;

INSERT dbo.Products (Name, Price)
SELECT CONCAT('Product ', N), 5 + N % 200 FROM #Numbers WHERE N <= 1000 ORDER BY N;

-- Orders are spread over customers the way they arrive in real life: interleaved, not grouped.
INSERT dbo.Orders (CustomerId, CreatedAt, Status)
SELECT 1 + (N - 1) % @Customers,
       DATEADD(MINUTE, N, '2024-01-01'),
       CASE N % 4 WHEN 0 THEN 'Pending' WHEN 1 THEN 'Paid' WHEN 2 THEN 'Shipped' ELSE 'Delivered' END
FROM #Numbers WHERE N <= @Orders
ORDER BY N;

INSERT dbo.OrderLines (OrderId, ProductId, Quantity, UnitPrice)
SELECT o.Id, p.Id, 1 + (o.Id + n.N) % 5, p.Price
FROM dbo.Orders o
JOIN #Numbers n ON n.N <= 3
JOIN dbo.Products p ON p.Id = 1 + (o.Id * 7 + n.N * 131) % 997 -- prime, so one customer buys many different products
ORDER BY o.Id, n.N;

UPDATE STATISTICS dbo.Orders WITH FULLSCAN;
UPDATE STATISTICS dbo.OrderLines WITH FULLSCAN;
