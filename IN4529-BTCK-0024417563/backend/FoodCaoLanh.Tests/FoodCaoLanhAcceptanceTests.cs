using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FoodCaoLanh.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FoodCaoLanh.Tests;

public class FoodCaoLanhFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"foodcaolanh_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = $"Data Source={_dbPath};Cache=Shared"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
    }
}

public class FoodCaoLanhAcceptanceTests
{
    private static async Task<(string AccessToken, string RefreshToken)> LoginTokensAsync(
        HttpClient client, string phone, string password = DbSeeder.DefaultDemoPassword)
    {
        var res = await client.PostAsJsonAsync("/api/auth/login", new { phone, password });
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        return (
            root.GetProperty("accessToken").GetString()!,
            root.GetProperty("refreshToken").GetString()!
        );
    }

    private static async Task<string> LoginAsync(HttpClient client, string phone, string password = DbSeeder.DefaultDemoPassword) =>
        (await LoginTokensAsync(client, phone, password)).AccessToken;

    private static HttpClient WithToken(WebApplicationFactory<Program> factory, string token)
    {
        var c = factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task SeedData_MeetsAcceptanceCriteria_AtLeast5Restaurants40Dishes3Drivers()
    {
        using var factory = new FoodCaoLanhFactory();
        var client = factory.CreateClient();

        var rests = await client.GetFromJsonAsync<JsonElement>("/api/restaurants");
        Assert.True(rests.GetArrayLength() >= 6);

        var totalDishes = rests.EnumerateArray().Sum(r => r.GetProperty("menuCount").GetInt32());
        Assert.True(totalDishes >= 40);

        var adminClient = WithToken(factory, await LoginAsync(client, "0900000001"));
        var summary = await adminClient.GetFromJsonAsync<JsonElement>("/api/admin/reports/summary");
        Assert.True(summary.GetProperty("approvedDrivers").GetInt32() >= 3);
    }

    [Fact]
    public async Task Security_RbacPolicyLogoutAndCorrelationId_Enforces401And403WithProblemDetails()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();

        // Thiếu token -> 401 + RFC 9457 ProblemDetails + CorrelationId + OWASP headers
        var unauthRes = await anon.GetAsync("/api/admin/reports/summary");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);
        Assert.Equal("application/problem+json", unauthRes.Content.Headers.ContentType?.MediaType);
        Assert.True(unauthRes.Headers.Contains("X-Content-Type-Options"));
        Assert.True(unauthRes.Headers.Contains("X-Correlation-Id"));

        // Khách gọi API Admin -> 403
        var custClient = WithToken(factory, await LoginAsync(anon, "0901000001"));
        var forbiddenRes = await custClient.GetAsync("/api/admin/reports/summary");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // Khách không có claim qr.issue (policy CanIssueQr) -> 403
        var qrForbidden = await custClient.GetAsync($"/api/orders/{Guid.NewGuid()}/handover-qr");
        Assert.Equal(HttpStatusCode.Forbidden, qrForbidden.StatusCode);

        // Đăng nhập sai mật khẩu -> 401
        var wrongPass = await anon.PostAsJsonAsync("/api/auth/login", new { phone = "0901000001", password = "WrongPassword1" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPass.StatusCode);

        // Tài xế chưa duyệt không thể đăng nhập -> 403
        var pendingLogin = await anon.PostAsJsonAsync("/api/auth/login", new { phone = "0903000099", password = DbSeeder.DefaultDemoPassword });
        Assert.Equal(HttpStatusCode.Forbidden, pendingLogin.StatusCode);

        // Đăng xuất thu hồi access token -> 401
        Assert.Equal(HttpStatusCode.OK, (await custClient.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await custClient.GetAsync("/api/orders/mine")).StatusCode);
    }

    [Fact]
    public async Task Auth_WeakPasswordRegistration_Returns400ProblemDetails()
    {
        using var factory = new FoodCaoLanhFactory();
        var client = factory.CreateClient();

        var weakRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            phone = "0909888777",
            password = "weak",
            fullName = "Test User",
            role = "Customer"
        });
        Assert.Equal(HttpStatusCode.BadRequest, weakRes.StatusCode);
        Assert.Equal("application/problem+json", weakRes.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Auth_RefreshTokenRotation_IssuesNewPairAndBlocksReplayAttack()
    {
        using var factory = new FoodCaoLanhFactory();
        var client = factory.CreateClient();

        var (_, refresh1) = await LoginTokensAsync(client, "0901000001");
        var refreshRes = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = refresh1 });
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);
        using var doc = JsonDocument.Parse(await refreshRes.Content.ReadAsStringAsync());
        var refresh2 = doc.RootElement.GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(refresh1, refresh2);

        // Reuse attack -> 401
        var replayRes = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = refresh1 });
        Assert.Equal(HttpStatusCode.Unauthorized, replayRes.StatusCode);
    }

    [Fact]
    public async Task Pagination_RestaurantsAndAdminUsers_NeverExposesPasswordHash()
    {
        using var factory = new FoodCaoLanhFactory();
        var client = factory.CreateClient();

        var paged = await client.GetFromJsonAsync<JsonElement>("/api/restaurants/paged?page=1&pageSize=2");
        Assert.Equal(1, paged.GetProperty("page").GetInt32());
        Assert.Equal(2, paged.GetProperty("items").GetArrayLength());
        Assert.True(paged.GetProperty("totalCount").GetInt32() >= 6);

        var adminClient = WithToken(factory, await LoginAsync(client, "0900000001"));
        var usersRaw = await adminClient.GetStringAsync("/api/admin/users/paged?page=1&pageSize=5");
        Assert.DoesNotContain("passwordHash", usersRaw, StringComparison.OrdinalIgnoreCase);
        using var usersDoc = JsonDocument.Parse(usersRaw);
        Assert.True(usersDoc.RootElement.GetProperty("totalCount").GetInt32() >= 8);
    }

    [Fact]
    public async Task Order_QT01_MixedRestaurantItems_Returns422ProblemDetails()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();
        var custClient = WithToken(factory, await LoginAsync(anon, "0901000001"));

        var rests = await anon.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var rest1Id = rests[0].GetProperty("id").GetGuid();
        var rest2Id = rests[1].GetProperty("id").GetGuid();
        var item1Id = (await anon.GetFromJsonAsync<JsonElement>($"/api/restaurants/{rest1Id}"))
            .GetProperty("categories")[0].GetProperty("items")[0].GetProperty("id").GetGuid();
        var item2Id = (await anon.GetFromJsonAsync<JsonElement>($"/api/restaurants/{rest2Id}"))
            .GetProperty("categories")[0].GetProperty("items")[0].GetProperty("id").GetGuid();
        var addrId = (await custClient.GetFromJsonAsync<JsonElement>("/api/customer/addresses"))[0].GetProperty("id").GetGuid();

        var res = await custClient.PostAsJsonAsync("/api/orders", new
        {
            restaurantId = rest1Id,
            deliveryAddressId = addrId,
            items = new[]
            {
                new { menuItemId = item1Id, quantity = 1 },
                new { menuItemId = item2Id, quantity = 1 }
            },
            paymentMethod = "COD"
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Contains("mixed_restaurants", body);
    }

    [Fact]
    public async Task Driver_QT02_AcceptsTwoConcurrentOrders_AndBlocksThirdWith409Conflict()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();
        var drvClient = WithToken(factory, await LoginAsync(anon, "0903000001"));

        // DbSeeder đã khởi tạo sẵn 3 đơn WaitingForDriver (1001, 1002, 1003)
        var available = await drvClient.GetFromJsonAsync<JsonElement>("/api/driver/available-orders");
        Assert.True(available.GetArrayLength() >= 3);

        var id1 = available[0].GetProperty("id").GetGuid();
        var id2 = available[1].GetProperty("id").GetGuid();
        var id3 = available[2].GetProperty("id").GetGuid();

        // Nhận đơn 1 -> 200 OK
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PostAsync($"/api/driver/orders/{id1}/accept", null)).StatusCode);
        // Nhận đơn 2 -> 200 OK (QT02 cho phép tối đa 2 đơn)
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PostAsync($"/api/driver/orders/{id2}/accept", null)).StatusCode);

        // Hồ sơ shipper báo activeOrderCount = 2 và không lộ mã 6 số
        var profile = await drvClient.GetFromJsonAsync<JsonElement>("/api/driver/me");
        Assert.Equal(2, profile.GetProperty("activeOrderCount").GetInt32());
        Assert.Equal(2, profile.GetProperty("maxConcurrentOrders").GetInt32());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("activeOrders")[0].GetProperty("deliveryConfirmCode").ValueKind);

        // Nhận đơn thứ 3 -> 409 Conflict (max_concurrent_orders_reached)
        var thirdRes = await drvClient.PostAsync($"/api/driver/orders/{id3}/accept", null);
        Assert.Equal(HttpStatusCode.Conflict, thirdRes.StatusCode);
        Assert.Contains("max_concurrent_orders_reached", await thirdRes.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EndToEndOrderFlow_QT03SixDigitCode_SignedQrAntiReplay_CodAndReview_Succeeds()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();

        var custClient = WithToken(factory, await LoginAsync(anon, "0901000001"));
        var restClient = WithToken(factory, await LoginAsync(anon, "0902000001"));
        var drvClient = WithToken(factory, await LoginAsync(anon, "0903000001"));

        var rests = await anon.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restId = rests[0].GetProperty("id").GetGuid();
        var itemId = (await anon.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restId}"))
            .GetProperty("categories")[0].GetProperty("items")[0].GetProperty("id").GetGuid();
        var addrId = (await custClient.GetFromJsonAsync<JsonElement>("/api/customer/addresses"))[0].GetProperty("id").GetGuid();

        // 1. Đặt đơn COD -> 201 Created + Location + tự sinh mã 6 số QT03
        var createRes = await custClient.PostAsJsonAsync("/api/orders", new
        {
            restaurantId = restId,
            deliveryAddressId = addrId,
            items = new[] { new { menuItemId = itemId, quantity = 2, note = "Ít hành" } },
            paymentMethod = "COD",
            couponCode = "CAOLANH15K",
            note = "Gọi trước khi tới"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        Assert.NotNull(createRes.Headers.Location);
        var order = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync()).RootElement;
        var orderId = order.GetProperty("id").GetGuid();
        var sixDigitPin = order.GetProperty("deliveryConfirmCode").GetString()!;
        Assert.Equal(6, sixDigitPin.Length);

        // 2. Quán chuyển: Confirmed -> Preparing -> WaitingForDriver
        Assert.Equal(HttpStatusCode.OK, (await restClient.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Confirmed" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await restClient.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Preparing" })).StatusCode);

        // QT04: Khách không được hủy sau khi Preparing
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await custClient.PostAsJsonAsync($"/api/orders/{orderId}/cancel", new { reason = "Đổi ý" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await restClient.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "WaitingForDriver" })).StatusCode);

        // 3. Tài xế nhận đơn -> Quán tạo QR ký số 15p -> Tài xế xác thực QR lần 1 (200), lần 2 (409 chống quét trùng)
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PostAsync($"/api/driver/orders/{orderId}/accept", null)).StatusCode);

        // Xác minh Driver không thấy mã 6 số qua GET /api/orders/{id}
        var driverOrderView = await drvClient.GetFromJsonAsync<JsonElement>($"/api/orders/{orderId}");
        Assert.Equal(JsonValueKind.Null, driverOrderView.GetProperty("deliveryConfirmCode").ValueKind);

        var qrRes = await restClient.GetFromJsonAsync<JsonElement>($"/api/orders/{orderId}/handover-qr");
        var signedPayload = qrRes.GetProperty("signedPayload").GetString()!;
        Assert.Equal(HttpStatusCode.BadRequest, (await drvClient.PostAsJsonAsync($"/api/orders/{orderId}/verify-qr", new { signedPayload = signedPayload + "X" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PostAsJsonAsync($"/api/orders/{orderId}/verify-qr", new { signedPayload })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await drvClient.PostAsJsonAsync($"/api/orders/{orderId}/verify-qr", new { signedPayload })).StatusCode);

        // 4. ArrivedAtRestaurant -> PickedUp -> Delivering
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "ArrivedAtRestaurant" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "PickedUp" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await drvClient.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivering" })).StatusCode);

        // 5. QT03: Nhập sai mã 6 số -> 400 BadRequest
        var wrongPin = sixDigitPin == "000000" ? "999999" : "000000";
        var wrongPinRes = await drvClient.PostAsJsonAsync($"/api/orders/{orderId}/confirm-delivery", new { deliveryCode = wrongPin, codCollected = true });
        Assert.Equal(HttpStatusCode.BadRequest, wrongPinRes.StatusCode);

        // QT06: Đúng mã 6 số nhưng chưa xác nhận thu COD -> 422
        var missingCod = await drvClient.PostAsJsonAsync($"/api/orders/{orderId}/confirm-delivery", new { deliveryCode = sixDigitPin, codCollected = false });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingCod.StatusCode);

        // QT03 + QT06: Đúng mã 6 số + xác nhận thu COD -> 200 OK (Delivered)
        var deliveredRes = await drvClient.PostAsJsonAsync($"/api/orders/{orderId}/confirm-delivery", new { deliveryCode = sixDigitPin, codCollected = true });
        Assert.Equal(HttpStatusCode.OK, deliveredRes.StatusCode);

        // 6. QT07: Khách đánh giá 1 lần thành công, lần 2 bị chặn 409
        Assert.Equal(HttpStatusCode.OK, (await custClient.PostAsJsonAsync($"/api/orders/{orderId}/review", new { restaurantRating = 5, driverRating = 5, comment = "Rất ngon và nhanh!" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await custClient.PostAsJsonAsync($"/api/orders/{orderId}/review", new { restaurantRating = 4, driverRating = 4, comment = "Lần 2" })).StatusCode);
    }

    [Fact]
    public async Task DriverAccept_TwoDriversConcurrently_OnlyOneSucceeds()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();
        var drv1Client = WithToken(factory, await LoginAsync(anon, "0903000001"));
        var drv2Client = WithToken(factory, await LoginAsync(anon, "0903000002"));

        var available = await drv1Client.GetFromJsonAsync<JsonElement>("/api/driver/available-orders");
        var orderId = available[0].GetProperty("id").GetGuid();

        var results = await Task.WhenAll(
            drv1Client.PostAsync($"/api/driver/orders/{orderId}/accept", null),
            drv2Client.PostAsync($"/api/driver/orders/{orderId}/accept", null)
        );

        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task WalletPayment_AndCancelBeforePreparing_RefundsFullAmount()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();
        var custClient = WithToken(factory, await LoginAsync(anon, "0901000001"));

        var wBefore = (await custClient.GetFromJsonAsync<JsonElement>("/api/customer/wallet")).GetProperty("balance").GetDecimal();
        var rests = await anon.GetFromJsonAsync<JsonElement>("/api/restaurants");
        var restId = rests[0].GetProperty("id").GetGuid();
        var itemId = (await anon.GetFromJsonAsync<JsonElement>($"/api/restaurants/{restId}"))
            .GetProperty("categories")[0].GetProperty("items")[0].GetProperty("id").GetGuid();
        var addrId = (await custClient.GetFromJsonAsync<JsonElement>("/api/customer/addresses"))[0].GetProperty("id").GetGuid();

        var createRes = await custClient.PostAsJsonAsync("/api/orders", new
        {
            restaurantId = restId,
            deliveryAddressId = addrId,
            items = new[] { new { menuItemId = itemId, quantity = 1 } },
            paymentMethod = "Wallet"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var ord = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync()).RootElement;
        var orderId = ord.GetProperty("id").GetGuid();
        var total = ord.GetProperty("total").GetDecimal();

        Assert.Equal(wBefore - total, (await custClient.GetFromJsonAsync<JsonElement>("/api/customer/wallet")).GetProperty("balance").GetDecimal());
        Assert.Equal(HttpStatusCode.OK, (await custClient.PostAsJsonAsync($"/api/orders/{orderId}/cancel", new { reason = "Hủy test hoàn ví" })).StatusCode);
        Assert.Equal(wBefore, (await custClient.GetFromJsonAsync<JsonElement>("/api/customer/wallet")).GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task DapperAnalytics_AndMissingResource404_WorkAsExpected()
    {
        using var factory = new FoodCaoLanhFactory();
        var anon = factory.CreateClient();
        var adminClient = WithToken(factory, await LoginAsync(anon, "0900000001"));
        var restClient = WithToken(factory, await LoginAsync(anon, "0902000001"));

        // MR2: Dapper Raw SQL Analytics (Admin)
        var platform = await adminClient.GetFromJsonAsync<JsonElement>("/api/admin/reports/analytics");
        Assert.Contains("Dapper", platform.GetProperty("queryEngine").GetString());
        Assert.True(platform.GetProperty("topRestaurants").GetArrayLength() >= 6);
        Assert.True(platform.GetProperty("topDrivers").GetArrayLength() >= 3);
        Assert.True(platform.GetProperty("statusBreakdown").GetArrayLength() >= 2);

        // MR2: Dapper Raw SQL Analytics (Restaurant owner)
        var ownedAnalytics = await restClient.GetFromJsonAsync<JsonElement>("/api/restaurants/me/analytics");
        Assert.True(ownedAnalytics.GetArrayLength() >= 1);

        // CodeLab Ch6 mandatory 404 test
        var missingRes = await adminClient.GetAsync($"/api/orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
        Assert.Equal("application/problem+json", missingRes.Content.Headers.ContentType?.MediaType);
    }
}
