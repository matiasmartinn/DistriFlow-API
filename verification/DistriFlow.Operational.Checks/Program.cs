using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DistriFlow.Domain.Common.ValueObjects;
using DistriFlow.Domain.Customers.ValueObjects;
using DistriFlow.Domain.Products.ValueObjects;
using DistriFlow.Infrastructure.Repositories;
using DistriFlow.Domain.Distributors.ValueObjects;
using DistriFlow.Domain.Orders;
using DistriFlow.Domain.Orders.Enums;
using DistriFlow.Domain.Orders.ValueObjects;
using DistriFlow.Domain.Users.ValueObjects;
using DistriFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

// Run from the API repository against an explicitly started local development API/database.
var baseUrl = Environment.GetEnvironmentVariable("OPERATIONAL_API_URL") ?? "http://localhost:5116/api/";
if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var apiUri) || !apiUri.IsLoopback)
    throw new InvalidOperationException("Only a local API is allowed.");
var configuration = new ConfigurationBuilder().SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "src/DistriFlow.Api"))
    .AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json", optional: true)
    .AddEnvironmentVariables().Build();
var connectionString = configuration.GetConnectionString("DistriFlowDb");
var database = new NpgsqlConnectionStringBuilder(connectionString);
if (database.Host is not ("localhost" or "127.0.0.1" or "::1"))
    throw new InvalidOperationException("Only a local development database is allowed.");
await using var db = new DistriFlowDbContext(new DbContextOptionsBuilder<DistriFlowDbContext>()
    .UseNpgsql(connectionString).UseSnakeCaseNamingConvention().Options);
using var http = new HttpClient { BaseAddress = apiUri, Timeout = TimeSpan.FromSeconds(20) };
var run = $"operational-{Guid.NewGuid():N}";
var password = $"Test-{Guid.NewGuid():N}!";
var checks = 0;

void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}; received {actual}.");
}
void Pass(string name) { checks++; Console.WriteLine($"PASS {name}"); }
string Text(JsonNode node, string key) => node[key]!.GetValue<string>();
int Number(JsonNode node, string key) => node[key]!.GetValue<int>();
Guid Id(JsonNode node) => Guid.Parse(Text(node, "id"));
async Task<JsonNode> Request(HttpMethod method, string path, object? body = null, string? token = null,
    int expected = 200, bool idempotent = false, string? replayKey = null)
{
    using var request = new HttpRequestMessage(method, path);
    if (body is not null) request.Content = JsonContent.Create(body);
    if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    if (idempotent || replayKey is not null) request.Headers.Add("Idempotency-Key", replayKey ?? Guid.NewGuid().ToString());
    using var response = await http.SendAsync(request);
    var content = await response.Content.ReadAsStringAsync();
    if ((int)response.StatusCode != expected && !(expected == 200 && (int)response.StatusCode == 204))
        throw new InvalidOperationException($"{method} {path}: {(int)response.StatusCode}, expected {expected}; {content}");
    return string.IsNullOrEmpty(content) ? new JsonObject() : JsonNode.Parse(content)!;
}
Task<JsonNode> Get(string path, string token) => Request(HttpMethod.Get, path, token: token);
async Task<(Guid Id, Guid UserId, string Token)> Tenant(string suffix)
{
    var email = $"{run}-{suffix}@example.test";
    var result = await Request(HttpMethod.Post, "Distributors", new {
        distributor = new { name = $"{run}-{suffix}", email, phone = "1123456789" },
        administrator = new { name = "Test Administrator", email, password }
    }, expected: 201);
    var login = await Request(HttpMethod.Post, "Auth/login", new { email, password });
    return (Id(result["distributor"]!), Id(result["administrator"]!), Text(login, "accessToken"));
}
async Task<(Guid Id, string Token)> Rep(string suffix, string adminToken)
{
    var email = $"{run}-{suffix}@example.test";
    var user = await Request(HttpMethod.Post, "Users", new { name = suffix, email, password, role = "SalesRep" }, adminToken, 201);
    var login = await Request(HttpMethod.Post, "Auth/login", new { email, password });
    return (Id(user), Text(login, "accessToken"));
}

var a = await Tenant("a");
var b = await Tenant("b");
var one = await Rep("one", a.Token);
var two = await Rep("two", a.Token);
var customer = await Request(HttpMethod.Post, "Customers", new {
    name = "Original customer", email = $"{run}-customer@example.test", phone = "1123456789", taxCondition = "FinalConsumer"
}, a.Token, 201);
var customerId = Id(customer);
var tenantId = DistributorId.From(a.Id);
await Request(HttpMethod.Get, "Orders/dashboard", expected: 401);
var empty = await Get("Orders/dashboard", b.Token);
Equal(0, Number(empty, "createdToday")); Equal(0, Number(empty, "draftCount"));
Equal(0, Number(empty, "confirmedToday")); Equal(0, empty["recentOrders"]!.AsArray().Count);
Pass("Empty dashboard and authentication");

await Request(HttpMethod.Put, "Auth/me/name", new { name = "  Corrected Rep  ", userId = two.Id }, one.Token);
Equal("Corrected Rep", Text(await Get("Auth/me", one.Token), "name"));
Equal("two", Text(await Get("Auth/me", two.Token), "name"));
Equal("SalesRep", Text(await Get("Auth/me", one.Token), "role"));
foreach (var invalid in new[] { " ", new string('a', 201) })
    await Request(HttpMethod.Put, "Auth/me/name", new { name = invalid }, one.Token, 400);
await Request(HttpMethod.Put, "Auth/me/name", new { name = "Corrected Administrator" }, a.Token);
Equal("Corrected Administrator", Text(await Get("Auth/me", a.Token), "name"));
Pass("Own-name updates, normalization, validation and session-derived identity");

await Request(HttpMethod.Put, $"Customers/{customerId}/commercial-info", new {
    name = "  Corrected Customer  ", zone = "Centro", taxCondition = "FinalConsumer"
}, a.Token);
Equal("Corrected Customer", Text(await Get($"Customers/{customerId}", a.Token), "name"));
await Request(HttpMethod.Put, $"Customers/{customerId}/commercial-info", new { zone = "Norte", taxCondition = "FinalConsumer" }, a.Token);
Equal("Corrected Customer", Text(await Get($"Customers/{customerId}", a.Token), "name"));
await Request(HttpMethod.Put, $"Customers/{customerId}/commercial-info", new { name = "Forbidden", taxCondition = "FinalConsumer" }, one.Token, 403);
await Request(HttpMethod.Put, $"Customers/{customerId}/commercial-info", new { name = "Forbidden", taxCondition = "FinalConsumer" }, b.Token, 404);
foreach (var invalid in new[] { " ", new string('a', 201) })
    await Request(HttpMethod.Put, $"Customers/{customerId}/commercial-info", new { name = invalid, taxCondition = "FinalConsumer" }, a.Token, 400);
Pass("Customer rename, old request compatibility, validation and role/tenant permissions");

var settings = await Get("DistributorConfigurations/current", a.Token);
settings["timeZone"] = "America/Argentina/Buenos_Aires";
await Request(HttpMethod.Put, "DistributorConfigurations/current", settings, a.Token);
var summary = await Get("Orders/dashboard", a.Token);
var today = DateOnly.Parse(Text(summary, "today"));
var timeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
var dayStart = TimeZoneInfo.ConvertTimeToUtc(today.ToDateTime(TimeOnly.MinValue), timeZone);
var nextDay = dayStart.AddDays(1);
Equal(nextDay, DateTime.Parse(Text(summary, "nextDayStartsAtUtc")).ToUniversalTime());
var sequence = 0;
Order Fixture(Guid owner, DateTime created)
{
    var order = Order.Start(tenantId, CustomerId.From(customerId), UserId.From(owner),
        $"FIXTURE-{++sequence:D6}", OrderOrigin.Online, created);
    db.Orders.Add(order);
    return order;
}
for (var index = 0; index < 23; index++) Fixture(one.Id, dayStart.AddHours(12).AddMinutes(index));
var boundary = Fixture(one.Id, dayStart);
Fixture(one.Id, dayStart.AddTicks(-10));
Fixture(one.Id, nextDay);
var anotherOwner = Fixture(two.Id, dayStart.AddHours(10));
Fixture(a.UserId, dayStart.AddDays(-2));
await db.SaveChangesAsync();
summary = await Get("Orders/dashboard", a.Token);
Equal(25, Number(summary, "createdToday")); Equal(28, Number(summary, "draftCount"));
Equal(10, summary["recentOrders"]!.AsArray().Count);
var own = await Get("Orders/dashboard", one.Token);
Equal(24, Number(own, "createdToday")); Equal(26, Number(own, "draftCount"));
foreach (var order in own["recentOrders"]!.AsArray()) Equal(one.Id.ToString(), Text(order!, "salesRepId"));
Equal(0, Number(await Get("Orders/dashboard", b.Token), "createdToday"));
Pass("Dashboard counts all pages, caps recent orders, scopes tenant and owner");

var localRange = $"localDateFrom={today:yyyy-MM-dd}&localDateTo={today:yyyy-MM-dd}";
var filtered = await Get($"Orders?{localRange}&pageSize=100", one.Token);
Equal(Number(own, "createdToday"), Number(filtered, "totalCount"));
if (!filtered["items"]!.AsArray().Any(item => Text(item!, "id") == boundary.Id.Value.ToString()))
    throw new InvalidOperationException("Start-of-day boundary was excluded.");
Equal(24, Number(await Get($"Orders?{localRange}&salesRepId={two.Id}", one.Token), "totalCount"));
Equal(25, Number(await Get($"Orders?{localRange}", a.Token), "totalCount"));
await Request(HttpMethod.Get, $"Orders/{anotherOwner.Id.Value}", token: one.Token, expected: 404);
foreach (var path in new[] { $"Orders?{localRange}&dateFrom={dayStart:O}", "Orders?dateField=Unknown", "Orders?localDateFrom=2026-03-02&localDateTo=2026-03-01" })
    await Request(HttpMethod.Get, path, token: a.Token, expected: 400);
Equal(1, Number(await Get($"Orders?salesRepId={two.Id}", a.Token), "totalCount"));
var historyPath = $"Customers/{customerId}/orders?pageSize=100";
var history = await Get($"{historyPath}&salesRepId={two.Id}", one.Token);
Equal(26, Number(history, "totalCount"));
foreach (var item in history["items"]!.AsArray()) Equal(one.Id.ToString(), Text(item!, "salesRepId"));
Equal(28, Number(await Get(historyPath, a.Token), "totalCount"));
await Request(HttpMethod.Get, historyPath, token: b.Token, expected: 404);
Pass("Customer history and administrator filters respect owner and distributor");
Pass("Local-day filters match cards, include midnight, exclude next day and prevent owner override");

var product = await Request(HttpMethod.Post, "Products", new { name = "Test Product", saleUnit = "unidad", basePrice = 10 }, a.Token, 201);
await Request(HttpMethod.Post, $"Stocks/by-product/{Id(product)}/increase", new { amount = 10 }, a.Token, idempotent: true);
var live = await Request(HttpMethod.Post, "Orders", new { customerId }, one.Token, 201, true);
live = await Request(HttpMethod.Post, $"Orders/{Id(live)}/lines", new { productId = Id(product), amount = 1, rowVersion = Number(live, "rowVersion") }, one.Token);
// Backdate only this suite's new draft so creation and confirmation fall on different days.
var liveId = OrderId.From(Id(live));
var liveEntity = await db.Orders.SingleAsync(order => order.DistributorId == tenantId && order.Id == liveId);
db.Entry(liveEntity).Property(order => order.CreatedAtUtc).CurrentValue = dayStart.AddDays(-2);
await db.SaveChangesAsync();
live = await Request(HttpMethod.Patch, $"Orders/{Id(live)}/confirm", new { rowVersion = Number(live, "rowVersion") }, one.Token, idempotent: true);
summary = await Get("Orders/dashboard", one.Token);
Equal(1, Number(summary, "confirmedToday")); Equal(24, Number(summary, "createdToday"));
var confirmed = await Get($"Orders?{localRange}&status=Confirmed&dateField=Confirmed", one.Token);
Equal(Number(summary, "confirmedToday"), Number(confirmed, "totalCount"));
Equal(0, Number(await Get($"Orders?{localRange}&status=Confirmed&dateField=Created", one.Token), "totalCount"));
var detail = await Get($"Orders/{Id(live)}", a.Token);
Equal("Corrected Customer", Text(detail, "customerName")); Equal("Corrected Rep", Text(detail, "salesRepName"));
await Request(HttpMethod.Patch, $"Orders/{Id(live)}/cancel", new { rowVersion = Number(live, "rowVersion"), cancellationReason = "Test reversal" }, one.Token, idempotent: true);
Equal(0, Number(await Get("Orders/dashboard", one.Token), "confirmedToday"));
Pass("Confirmation date differs from creation, names refresh and cancellation updates summary");

foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch })
{
    var path = method == HttpMethod.Post ? $"Orders/{anotherOwner.Id.Value}/lines"
        : method == HttpMethod.Put || method == HttpMethod.Delete ? $"Orders/{anotherOwner.Id.Value}/lines/{Id(product)}?rowVersion=1"
        : $"Orders/{anotherOwner.Id.Value}/confirm";
    await Request(method, path, method == HttpMethod.Delete ? null : new { productId = Id(product), amount = 1, rowVersion = 1 }, one.Token, 404, method == HttpMethod.Patch);
}
await Request(HttpMethod.Patch, $"Orders/{anotherOwner.Id.Value}/cancel", new { rowVersion = 1, cancellationReason = "Forbidden" }, one.Token, 404, true);
Pass("Other preventista cannot add/change/remove lines, confirm or cancel");

var foreignOrder = $"Orders/{anotherOwner.Id.Value}";
await Request(HttpMethod.Get, foreignOrder, token: b.Token, expected: 404);
var addLine = new { productId = Id(product), amount = 1, rowVersion = Number(await Get(foreignOrder, a.Token), "rowVersion") };
await Request(HttpMethod.Post, $"{foreignOrder}/lines", addLine, b.Token, 404);
var edited = await Request(HttpMethod.Post, $"{foreignOrder}/lines", addLine, a.Token);

async Task<string> ChangeRoleAndLogin(string role)
{
    await Request(HttpMethod.Patch, $"Users/{one.Id}/role", new { role }, a.Token);
    var login = await Request(HttpMethod.Post, "Auth/login", new { email = $"{run}-one@example.test", password });
    return Text(login, "accessToken");
}

var promoted = await ChangeRoleAndLogin("Administrator");
var key = Guid.NewGuid().ToString();
var confirmBody = new { rowVersion = Number(edited, "rowVersion") };
await Request(HttpMethod.Patch, $"{foreignOrder}/confirm", confirmBody, promoted, replayKey: key);
var demoted = await ChangeRoleAndLogin("SalesRep");
var balancePath = $"Stocks/by-product/{Id(product)}";
var afterConfirmation = await Get(balancePath, a.Token);
var conflict = await Request(HttpMethod.Patch, $"{foreignOrder}/confirm", confirmBody, demoted, 409, replayKey: key);
Equal("idempotency.key_conflict", Text(conflict, "code"));
Equal(false, conflict.AsObject().ContainsKey("salesRepId"));
Equal(false, conflict.AsObject().ContainsKey("lines"));
Equal(false, conflict.ToJsonString().Contains(two.Id.ToString()));
Equal(true, JsonNode.DeepEquals(afterConfirmation, await Get(balancePath, a.Token)));
Equal(1, Number(await Get($"Stocks/movements?referenceId={anotherOwner.Id.Value}", a.Token), "totalCount"));
Pass("Administrator access stays within tenant and a demoted user cannot replay another owner's confirmation");

// Santiago advances at midnight on this date; the local calendar must handle the skipped hour.
settings = await Get("DistributorConfigurations/current", a.Token);
settings["timeZone"] = "America/Santiago";
await Request(HttpMethod.Put, "DistributorConfigurations/current", settings, a.Token);
// Santiago skips 00:00 on September 6. The local day runs from 04:00Z to 03:00Z.
var santiagoStart = new DateTime(2026, 9, 6, 4, 0, 0, DateTimeKind.Utc);
var santiagoEnd = santiagoStart.AddHours(23);
var calendarRep = await Rep("calendar", a.Token);
Fixture(calendarRep.Id, santiagoStart.AddMicroseconds(-1));
var firstInstant = Fixture(calendarRep.Id, santiagoStart);
var lastInstant = Fixture(calendarRep.Id, santiagoEnd.AddMicroseconds(-1));
Fixture(calendarRep.Id, santiagoEnd);
await db.SaveChangesAsync();
var shortDay = await Get("Orders?localDateFrom=2026-09-06&localDateTo=2026-09-06", calendarRep.Token);
Equal(2, Number(shortDay, "totalCount"));
Equal(lastInstant.Id.Value, Id(shortDay["items"]![0]!));
Equal(firstInstant.Id.Value, Id(shortDay["items"]![1]!));
Equal(3, Number(await Get("Orders?localDateFrom=2026-09-06", calendarRep.Token), "totalCount"));
Equal(3, Number(await Get("Orders?localDateTo=2026-09-06", calendarRep.Token), "totalCount"));
var utcRange = await Get($"Orders?dateFrom={santiagoStart:O}&dateTo={santiagoEnd:O}", calendarRep.Token);
Equal(3, Number(utcRange, "totalCount"));
Pass("Santiago skips midnight, local days exclude the next day and explicit UTC bounds stay inclusive");
var inconsistent = await Request(HttpMethod.Post, "Orders", new { customerId }, one.Token, 201, true);
var orderId = Id(inconsistent);
inconsistent = await Request(HttpMethod.Post, $"Orders/{orderId}/lines",
    new { productId = Id(product), amount = 2, rowVersion = Number(inconsistent, "rowVersion") }, one.Token);
inconsistent = await Request(HttpMethod.Patch, $"Orders/{orderId}/confirm",
    new { rowVersion = Number(inconsistent, "rowVersion") }, one.Token, idempotent: true);
// Detach only this synthetic exit from its order to simulate a missing confirmation record.
Equal(1, await db.StockMovements.Where(m => m.DistributorId == tenantId && m.ReferenceId == orderId)
    .ExecuteUpdateAsync(update => update.SetProperty(m => m.ReferenceId, (Guid?)null)));
var stockPath = $"Stocks/by-product/{Id(product)}";
var beforeReversal = await Get(stockPath, a.Token);
var rejection = await Request(HttpMethod.Patch, $"Orders/{orderId}/cancel",
    new { rowVersion = Number(inconsistent, "rowVersion"), cancellationReason = "Missing exit" }, one.Token, 409, true);
Equal("order.stock_reversal_unavailable", Text(rejection, "code"));
Equal("Confirmed", Text(await Get($"Orders/{orderId}", a.Token), "status"));
Equal(true, JsonNode.DeepEquals(beforeReversal, await Get(stockPath, a.Token)));
Equal(0, Number(await Get($"Stocks/movements?referenceId={orderId}", a.Token), "totalCount"));
Pass("Missing confirmation exit prevents reversal and leaves order and stock unchanged");

var repository = new StockRepository(db);
var stockProduct = ProductId.From(Id(product));
await using (var transaction = await db.Database.BeginTransactionAsync())
{
    var wrongUnit = await repository.TryIncreaseAsync(tenantId, stockProduct, Quantity.Create(1, SaleUnit.Create("caja")));
    Equal(true, wrongUnit is null);
    await transaction.RollbackAsync();
}
Pass("Stock rejects an incompatible sale unit");

var refused = false;
try
{
    await repository.TryIncreaseAsync(tenantId, stockProduct, Quantity.Create(1, SaleUnit.Create("unidad")));
}
catch (InvalidOperationException)
{
    refused = true;
}
Equal(true, refused);
Equal(true, JsonNode.DeepEquals(beforeReversal, await Get(stockPath, a.Token)));
Pass("Stock writes require a transaction before modifying the balance");

await Request(HttpMethod.Patch, $"Customers/{customerId}/deactivate", new { reason = "Test" }, a.Token);
await Request(HttpMethod.Put, $"Customers/{customerId}/commercial-info", new { name = "Inactive", taxCondition = "FinalConsumer" }, a.Token, 400);
await Request(HttpMethod.Patch, $"Users/{one.Id}/deactivate", new { reason = "Test" }, a.Token);
await Request(HttpMethod.Put, "Auth/me/name", new { name = "Disabled" }, one.Token, 403);
Pass("Inactive customers cannot be renamed and disabled sessions cannot edit profile");
Console.WriteLine($"{checks} operational integration checks passed. Synthetic tenants: {a.Id}, {b.Id}.");
