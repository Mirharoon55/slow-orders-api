# slow-orders-api

A small ASP.NET Core + SQL Server API with a common production problem, and the fix.
The endpoint returns a customer's 20 newest orders with their lines. It took about **1 second**. After the fix it takes **under 1 millisecond**, and the JSON is the same byte for byte.

## Results

500,000 orders, 1,500,000 order lines, 100 requests per row:

| Code | Indexes | SQL queries per request | Pages read per request | Median | p95 |
|---|---|---:|---:|---:|---:|
| **before** | **no** | **81** | **128,782** | **1,032 ms** | **1,076 ms** |
| after | no | 1 | 8,438 | 307 ms | 320 ms |
| before | yes | 81 | 183 | 14.2 ms | 15.5 ms |
| **after** | **yes** | **1** | **183** | **0.7 ms** | **0.9 ms** |

There were two separate problems, so each one is measured on its own:

1. **Missing indexes.** SQL Server does not create an index for a foreign key. Without one, it read the whole `OrderLines` table again for every order.
2. **N+1 queries.** The code ran one query for the orders, one more for the lines of each order, and one for each product: 81 in total.

The indexes gave the bigger win here. The query rewrite matters more in production than this table shows: the database was on the same machine, so a round trip cost almost nothing. With 1 ms of network between the API and the database, 81 queries add about 80 ms and 1 query adds about 1 ms.

## The fix

- [`OrderQueries.cs`](src/SlowOrders.Api/OrderQueries.cs): the before and after code, side by side. The new version is one EF Core query that selects only the columns the response needs.
- [`002_indexes_up.sql`](src/SlowOrders.Api/Db/002_indexes_up.sql): two covering indexes. [`002_indexes_down.sql`](src/SlowOrders.Api/Db/002_indexes_down.sql) removes them again.

**What it costs:** every insert into `Orders` and `OrderLines` now also updates an index, and the indexes take disk space. That is a good trade for a table that is read far more often than it is written. Check that first on a write-heavy table.

## How I know it is safe

The tests run against a real SQL Server database, not an in-memory one:

- The new endpoint returns exactly the same JSON as the old one. This test caught a real difference in my first version: adding up the total in SQL changed `1122.00` to `1122.0000`.
- The new endpoint uses 1 query for 1 order and 1 query for 20 orders. If someone brings the N+1 back, this test fails.
- Order, totals, unknown customers and the page size limit are covered too.

Every response has an `X-Sql-Queries` header, so an N+1 is easy to spot.

## Run it

You need the .NET 10 SDK and SQL Server LocalDB (Windows). For another SQL Server, set `TEST_SQL` to its connection string for the tests.

```
dotnet test
dotnet run -c Release --project bench/SlowOrders.Bench
```

The benchmark creates the `SlowOrdersDemo` database (about 460 MB), fills it and prints the table above. After that you can call the API yourself:

```
dotnet run --project src/SlowOrders.Api
curl -i http://localhost:5000/slow/customers/42/orders
curl -i http://localhost:5000/fast/customers/42/orders
```

## How it was measured

.NET 10, EF Core 10, SQL Server 2019 LocalDB, Intel i7-10850H, 32 GB RAM. Requests ran one at a time, in process, after 5 warm-up requests with the same customers for each row. I ran the whole benchmark twice; the medians differed by less than 3%. The raw output is in [`docs/bench_raw.txt`](docs/bench_raw.txt). Your numbers will differ, but the number of queries and pages should not.

## Claude Code setup

This repo also has a small Claude Code setup: project notes, permissions, a hook that runs the tests before Claude can finish, one skill and one read-only review agent. What each part does: [docs/claude-code-setup.md](docs/claude-code-setup.md).

My video course on these parts, with this project as the example: [Claude Code in Practice](https://aiconcepts2.gumroad.com/l/claude-code-in-practice).
