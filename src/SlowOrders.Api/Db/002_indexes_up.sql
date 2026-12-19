-- Matches the query: filter by customer, newest first. Id breaks ties between equal dates.
CREATE INDEX IX_Orders_CustomerId_CreatedAt
    ON dbo.Orders (CustomerId, CreatedAt DESC, Id DESC)
    INCLUDE (Status);

-- Finds the lines of an order. INCLUDE makes it covering, so there is no key lookup per line.
CREATE INDEX IX_OrderLines_OrderId
    ON dbo.OrderLines (OrderId)
    INCLUDE (ProductId, Quantity, UnitPrice);
