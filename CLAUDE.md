# slow-orders-api

ASP.NET Core minimal API + EF Core + SQL Server. It shows one performance problem and its fix, side by side.

## Commands
- Build: `dotnet build slow-orders-api.slnx`
- Test: `dotnet test` (needs SQL Server LocalDB, or set `TEST_SQL` to a connection string)
- Benchmark: `dotnet run -c Release --project bench/SlowOrders.Bench`. It creates a database of about 460 MB. Run it only when asked.

## Rules
- `SlowAsync` and `SlowSummaryAsync` are slow on purpose. Never "fix" them in place: add a new method next to the old one.
- A faster query must return the same JSON as the old one. Prove it with a test that compares both responses.
- Prove the query count with the `X-Sql-Queries` header, not by reading the code.
- Tests run on a real SQL Server. Never switch them to the EF in-memory provider: it hides SQL differences.
- Never type a benchmark number by hand. Numbers in the README come from `docs/bench_raw.txt`.
- Schema changes go in a new numbered script in `src/SlowOrders.Api/Db/`. Do not edit `001_schema.sql`.

## Where things are
- `src/SlowOrders.Api/OrderQueries.cs`: all queries, before and after
- `src/SlowOrders.Api/QueryCounter.cs`: counts the SQL commands for the header
- `tests/SlowOrders.Tests/OrdersTests.cs`: same JSON, query count, limits
