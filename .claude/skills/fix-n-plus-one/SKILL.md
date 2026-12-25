---
name: fix-n-plus-one
description: Fix an endpoint that sends one SQL query per row (N+1). Use when an endpoint is slow, when X-Sql-Queries grows with the number of rows, or when the user mentions N+1.
---

1. **Prove the problem.** Call the endpoint with 1 row and with 20 rows and compare `X-Sql-Queries`. If the number does not grow, stop and say it is not an N+1.
2. **Write the tests first**, in `OrdersTests.cs`:
   - the new endpoint returns exactly the same JSON as the old one
   - the new endpoint uses the same number of queries for 1 row and for 20 rows
3. **Add a new method** next to the old one in `OrderQueries.cs`: one query, `Select` only the columns the response needs, `AsNoTracking`. Keep the old method.
4. **Watch the decimals.** A sum done in SQL can change `1122.00` to `1122.0000`. The JSON test catches it.
5. **Run `dotnet test`** and report the query count before and after. Do not claim a time in milliseconds unless the benchmark was run.
6. **Mention missing indexes**, but do not add one without asking: every index makes inserts slower.
