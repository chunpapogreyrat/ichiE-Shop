using System.Net;
using System.Text;
using System.Text.Json;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.SharedKernel;
using IchiEShop.Test.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>Trợ lý AI trong khung chat: chỉ gợi ý hàng có thật, mỗi khách 10 câu / ngày, lỗi thì không mất lượt.</summary>
public class AssistantServiceTests
{
    private sealed class MemoryQuota : IAssistantQuota
    {
        public Dictionary<string, int> Used { get; } = new();
        public int ShopUsed { get; private set; }

        public Task<int> UsedAsync(DateOnly day, string key) => Task.FromResult(Used.GetValueOrDefault(key));

        public Task<AssistantQuotaResult> TakeAsync(DateOnly day, string key, int visitorLimit, int shopLimit)
        {
            if (Used.GetValueOrDefault(key) >= visitorLimit) return Task.FromResult(AssistantQuotaResult.VisitorLimit);
            if (ShopUsed >= shopLimit) return Task.FromResult(AssistantQuotaResult.ShopLimit);
            Used[key] = Used.GetValueOrDefault(key) + 1;
            ShopUsed++;
            return Task.FromResult(AssistantQuotaResult.Taken);
        }

        public Task ReturnAsync(DateOnly day, string key)
        {
            Used[key]--;
            ShopUsed--;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeModel : IAssistantModel
    {
        public Func<AssistantModelAnswer> Reply { get; set; } = () => new("Mình gợi ý nhé.", [], false);
        public int Calls { get; private set; }
        public string Instructions { get; private set; } = "";
        public IReadOnlyList<AssistantModelTurn> History { get; private set; } = [];
        public string Question { get; private set; } = "";

        public Task<AssistantModelAnswer> AskAsync(string instructions, IReadOnlyList<AssistantModelTurn> history, string question, CancellationToken ct)
        {
            Calls++;
            (Instructions, History, Question) = (instructions, history, question);
            return Task.FromResult(Reply());
        }
    }

    private sealed record Shop(AssistantService Svc, FakeModel Model, MemoryQuota Quota, int[] Ids);

    private static Shop Setup(Action<AssistantOptions>? configure = null)
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        ctx.Set<CatalogCategory>().Add(new CatalogCategory { Id = 1, Title = "Gundam / Gunpla", Slug = "gundam" });
        var ids = Enumerable.Range(0, 6).Select(_ => TestIds.Next()).OrderBy(x => x).ToArray();
        CatalogProduct P(int i, string name, decimal price, int stock, string status = "Available") => new()
        {
            Id = ids[i], Name = name, Slug = "p" + ids[i], SKU = "S", CategoryId = 1, Price = price, StockQuantity = stock, ProductStatus = status,
            PrimaryImageUrl = "assets/" + i + ".jpg", RowVersion = new byte[8]
        };
        var sale = P(1, "Gundam Epyon", 379000m, 7, "Sale");
        sale.OldPrice = 500000m;
        ctx.AddRange(P(0, "Wing Gundam Zero", 379000m, 2), sale, P(2, "Hyperion", 1990000m, 20), P(3, "Nu Gundam", 900000m, 5),
            P(4, "Sinanju đã hết", 800000m, 0), P(5, "Volcalion đặt trước", 1380000m, 0, "PreOrder"));
        ctx.AddRange(
            new StaticPage { Slug = "chinh-sach-doi-tra", Title = "Đổi trả", Content = "Trong 7 ngày.", IsPublished = true, Position = 1 },
            new StaticPage { Slug = "chinh-sach-van-chuyen", Title = "Vận chuyển", Content = "Bản nháp chưa đăng.", IsPublished = false, Position = 2 });
        ctx.SaveChanges();

        var options = new AssistantOptions { ApiKey = "khoa-thu" };
        configure?.Invoke(options);
        var (model, quota) = (new FakeModel(), new MemoryQuota());
        return new Shop(new AssistantService(uow, quota, model, Options.Create(options), NullLogger<AssistantService>.Instance), model, quota, ids);
    }

    private static AskAssistantDto Ask(string question = "Gundam dưới 500k?", string ip = "203.0.113.7") => new() { Question = question, ClientIp = ip, AdultConfirmed = true };

    [Fact]
    public async Task SuggestsOnlyRealProducts_AtMostThree_WithShopPrices()
    {
        var s = Setup();
        s.Model.Reply = () => new("  Hai mẫu này hợp.  ", [s.Ids[1], 999999, s.Ids[4], s.Ids[1], s.Ids[5], s.Ids[0], s.Ids[2]], false);

        var answer = await s.Svc.AskAsync(Ask(), "khach");

        Assert.Equal((AssistantOutcomes.Answered, "Hai mẫu này hợp.", 10, 9), (answer.Outcome, answer.Reply, answer.Limit, answer.Remaining));
        Assert.Equal(new[] { s.Ids[1], s.Ids[5], s.Ids[0] }, answer.Products.Select(p => p.Id));   // bỏ mã bịa, mã trùng, món đã hết
        Assert.Equal((379000m, 500000m, "assets/1.jpg", false), (answer.Products[0].Price, answer.Products[0].OldPrice, answer.Products[0].ImageUrl, answer.Products[0].IsPreOrder));
        Assert.True(answer.Products[1].IsPreOrder);
    }

    [Fact]
    public async Task ModelSees_SellableProducts_AndPublishedPolicies()
    {
        var s = Setup();
        await s.Svc.AskAsync(Ask(), "khach");

        Assert.Contains($"{s.Ids[0]} | Wing Gundam Zero | Gundam / Gunpla | ", s.Model.Instructions);
        Assert.Contains("379.000đ (giá cũ 500.000đ)", s.Model.Instructions);
        Assert.Contains("sắp hết", s.Model.Instructions);
        Assert.Contains("pre-order", s.Model.Instructions);
        Assert.Contains("Trong 7 ngày.", s.Model.Instructions);
        Assert.DoesNotContain("Sinanju", s.Model.Instructions);
        var order = new[] { "Wing Gundam Zero", "Gundam Epyon", "Nu Gundam", "Volcalion", "Hyperion" }.Select(n => s.Model.Instructions.IndexOf(n, StringComparison.Ordinal)).ToList();
        Assert.Equal(order.Order(), order);   // giá tăng dần, AI mới chọn đúng tầm giá
        Assert.DoesNotContain("Bản nháp", s.Model.Instructions);
    }

    [Fact]
    public async Task EleventhQuestionOfTheDay_IsNotSentToTheModel()
    {
        var s = Setup();
        for (var i = 0; i < 10; i++) Assert.Equal(9 - i, (await s.Svc.AskAsync(Ask(), "khach")).Remaining);

        var over = await s.Svc.AskAsync(Ask(), "khach");
        Assert.Equal((AssistantOutcomes.VisitorLimit, true, 0), (over.Outcome, over.ContactShop, over.Remaining));
        Assert.Equal(10, s.Model.Calls);
        Assert.Equal(0, (await s.Svc.GetStatusAsync("khach", null)).Remaining);
        Assert.Equal(AssistantOutcomes.Answered, (await s.Svc.AskAsync(Ask(), "khach2")).Outcome);
    }

    [Fact]
    public async Task ShopCap_StopsEveryone_WithoutUsingTheCustomersTurn()
    {
        var s = Setup(o => o.ShopDailyLimit = 1);
        await s.Svc.AskAsync(Ask(), "khach");
        var over = await s.Svc.AskAsync(Ask(), "khach2");
        Assert.Equal((AssistantOutcomes.ShopLimit, true, 10, 1), (over.Outcome, over.ContactShop, over.Remaining, s.Model.Calls));
    }

    [Fact]
    public async Task FailedCall_GivesTheTurnBack_AndOffersAPerson()
    {
        var s = Setup();
        s.Model.Reply = () => throw new AssistantModelException("529");
        var answer = await s.Svc.AskAsync(Ask(), "khach");
        Assert.Equal((AssistantOutcomes.Unavailable, true, 10, 0), (answer.Outcome, answer.ContactShop, answer.Remaining, s.Quota.ShopUsed));

        s.Model.Reply = () => throw new InvalidOperationException();
        await Assert.ThrowsAsync<InvalidOperationException>(() => s.Svc.AskAsync(Ask(), "khach"));
        Assert.Equal((0, 0), (s.Quota.Used["u:khach"], s.Quota.ShopUsed));
    }

    [Fact]
    public async Task FreeTierUsedUp_SaysSo_AndGivesTheTurnBack()
    {
        var s = Setup();
        s.Model.Reply = () => throw new AssistantModelException("hết lượt") { QuotaExhausted = true };
        var answer = await s.Svc.AskAsync(Ask(), "khach");
        Assert.Equal((AssistantOutcomes.ShopLimit, true, 10, 0), (answer.Outcome, answer.ContactShop, answer.Remaining, s.Quota.ShopUsed));
        Assert.Contains("hết lượt", answer.Reply);
    }

    [Theory]
    [InlineData("gemini-3.5-flash-lite,gemini-3.6-flash", "Gemini của Google", true)]
    [InlineData("claude-haiku-5-5", "Claude của Anthropic", false)]
    [InlineData("@cf/google/gemma-4-26b-a4b-it", "Workers AI của Cloudflare", false)]
    public async Task Gemini_NeedsAgeConfirmation_BeforeAnythingIsSent(string model, string provider, bool adultsOnly)
    {
        var s = Setup(o => (o.Model, o.CloudflareAccountId) = (model, "tai-khoan"));
        var status = await s.Svc.GetStatusAsync("khach", null);
        Assert.Equal((provider, adultsOnly), (status.Provider, status.AdultsOnly));

        var dto = Ask();
        dto.AdultConfirmed = false;
        if (adultsOnly)
        {
            await Assert.ThrowsAsync<BusinessException>(() => s.Svc.AskAsync(dto, "khach"));
            Assert.Equal((0, 0), (s.Model.Calls, s.Quota.Used.Count));
        }
        else Assert.Equal(AssistantOutcomes.Answered, (await s.Svc.AskAsync(dto, "khach")).Outcome);
    }

    [Fact]
    public async Task Cloudflare_WithoutAccountId_IsTurnedOff() =>
        Assert.False((await Setup(o => o.Model = "@cf/a/mot").Svc.GetStatusAsync("khach", null)).Enabled);

    [Theory]
    [InlineData("Gọi mình 0909 877 520 nhé", "Gọi mình [đã ẩn] nhé")]
    [InlineData("sđt +84909877520, mail khach.a+1@gmail.com", "sđt [đã ẩn], mail [đã ẩn]")]
    [InlineData("Đơn ICE261211481497 tầm 1.380.000đ", "Đơn ICE261211481497 tầm 1.380.000đ")]
    public async Task PhoneAndEmail_AreHidden_BeforeLeavingTheShop(string typed, string sent)
    {
        var s = Setup();
        var dto = Ask(typed);
        dto.History = [new AssistantTurnDto { Question = typed, Reply = "Chào bạn." }];
        await s.Svc.AskAsync(dto, "khach");
        Assert.Equal((sent, sent), (s.Model.Question, s.Model.History.Single().Question));
    }

    [Fact]
    public async Task Guests_AreCountedByNetwork_WithoutStoringTheIp()
    {
        var s = Setup();
        foreach (var ip in new[] { "203.0.113.7", "::ffff:203.0.113.7", "203.0.113.8", "2001:db8:1:2::1", "2001:db8:1:2:aaaa::9", "2001:db8:1:3::1" })
            await s.Svc.AskAsync(Ask(ip: ip), null);

        Assert.Equal(new[] { 2, 1, 2, 1 }, s.Quota.Used.Values);   // IPv6: cùng mạng /64 tính là một khách
        Assert.All(s.Quota.Used.Keys, k => Assert.Matches("^g:[0-9A-F]{32}$", k));
        Assert.Equal(8, (await s.Svc.GetStatusAsync(null, "203.0.113.7")).Remaining);
    }

    [Fact]
    public async Task WithoutApiKey_AssistantIsOff()
    {
        var s = Setup(o => o.ApiKey = " ");
        Assert.False((await s.Svc.GetStatusAsync("khach", null)).Enabled);
        var answer = await s.Svc.AskAsync(Ask(), "khach");
        Assert.Equal((AssistantOutcomes.Unavailable, true, 0), (answer.Outcome, answer.ContactShop, s.Model.Calls));
    }

    [Fact]
    public async Task BlankOrTooLongQuestion_IsRejected_WithoutUsingATurn()
    {
        var s = Setup();
        await Assert.ThrowsAsync<BusinessException>(() => s.Svc.AskAsync(Ask("   "), "khach"));
        await Assert.ThrowsAsync<BusinessException>(() => s.Svc.AskAsync(Ask(new string('a', 501)), "khach"));
        Assert.Empty(s.Quota.Used);
    }

    [Fact]
    public async Task FollowUpQuestion_CarriesTheLastThreeTurns_Trimmed()
    {
        var s = Setup();
        var dto = Ask("Còn cái nào rẻ hơn không?");
        dto.History = Enumerable.Range(1, 5).Select(i => new AssistantTurnDto { Question = "Câu " + i, Reply = new string('x', 2000), ProductIds = [1, 2, 3, 4], ContactShop = i == 5 })
            .Append(new AssistantTurnDto { Question = " ", Reply = "bỏ" }).Append(new AssistantTurnDto()).ToList();
        await s.Svc.AskAsync(dto, "khach");

        Assert.Equal(new[] { "Câu 3", "Câu 4", "Câu 5" }, s.Model.History.Select(h => h.Question));
        Assert.All(s.Model.History, h => Assert.Equal((1500, 3), (h.Answer.Reply.Length, h.Answer.ProductIds.Count)));
        Assert.Equal(new[] { false, false, true }, s.Model.History.Select(h => h.Answer.ContactShop));
    }
}

/// <summary>Lời gọi Claude API thật (<see cref="ClaudeAssistantModel"/>) với máy chủ giả: đúng dạng yêu cầu, đọc đúng kết quả và lỗi.</summary>
public class ClaudeAssistantModelTests
{
    private sealed class FakeApi(Func<HttpResponseMessage> reply) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, JsonElement Body)> Seen { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Seen.Add((request, JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)).RootElement));
            return reply();
        }
    }

    private static HttpResponseMessage Message(string text, string stopReason = "end_turn") => Json(HttpStatusCode.OK, new
    {
        id = "msg_1", type = "message", role = "assistant", model = "claude-haiku-5-5", stop_reason = stopReason, stop_sequence = (string?)null,
        content = text.Length == 0 ? [] : new object[] { new { type = "text", text, citations = (object?)null } },
        usage = new { input_tokens = 12, output_tokens = 30, cache_read_input_tokens = 4000, cache_creation_input_tokens = 0 }
    });

    private static HttpResponseMessage Error(HttpStatusCode status, string type) => Json(status, new { type = "error", error = new { type, message = "x" } });

    private static HttpResponseMessage Json(HttpStatusCode status, object body) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };

    private static (ClaudeAssistantModel Model, FakeApi Api) Setup(Func<HttpResponseMessage> reply, string modelId = "claude-haiku-5-5")
    {
        var api = new FakeApi(reply);
        var options = new AssistantOptions { ApiKey = " khoa-thu\n", Model = modelId };
        return (new ClaudeAssistantModel(new HttpClient(api), Options.Create(options), NullLogger<ClaudeAssistantModel>.Instance), api);
    }

    private static Task<AssistantModelAnswer> Ask(ClaudeAssistantModel m, params AssistantModelTurn[] history) =>
        m.AskAsync("Hướng dẫn", history, "Còn cái nào rẻ hơn?", CancellationToken.None);

    [Fact]
    public async Task SendsExpectedRequest_AndReadsTheAnswer()
    {
        var (model, api) = Setup(() => Message("""{"reply":"Có Epyon nhé.","productIds":[6,5],"contactShop":true}"""));
        var answer = await Ask(model, new AssistantModelTurn("Gundam nào đẹp?", new("Wing Zero đẹp.", [5], false)));

        Assert.Equal(("Có Epyon nhé.", true), (answer.Reply, answer.ContactShop));
        Assert.Equal(new[] { 6, 5 }, answer.ProductIds);

        var (request, body) = Assert.Single(api.Seen);
        Assert.Equal("Bearer khoa-thu", request.Headers.Authorization?.ToString());   // SDK gửi khóa kiểu Bearer từ bản API 2026-10-21
        Assert.Equal("claude-haiku-5-5", body.GetProperty("model").GetString());
        Assert.Equal("low", body.GetProperty("output_config").GetProperty("effort").GetString());
        Assert.Equal("json_schema", body.GetProperty("output_config").GetProperty("format").GetProperty("type").GetString());
        Assert.Equal("ephemeral", body.GetProperty("system")[0].GetProperty("cache_control").GetProperty("type").GetString());
        Assert.Equal(new[] { "user", "assistant", "user" }, body.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()));
        Assert.Contains("Wing Zero đẹp.", body.GetProperty("messages")[1].GetProperty("content").GetString());   // không bị đổi thành \uXXXX
    }

    [Theory]
    [InlineData("claude-haiku-5-5", false)]   // Haiku không có mô hình dự phòng phía máy chủ
    [InlineData("claude-sonnet-5-5", true)]
    [InlineData("claude-opus-5-5", true)]
    public async Task Fallback_IsOnlySentToModelsThatHaveOne(string modelId, bool expected)
    {
        var (model, api) = Setup(() => Message("""{"reply":"Chào bạn.","productIds":[],"contactShop":false}"""), modelId);
        await Ask(model);

        var (request, body) = Assert.Single(api.Seen);
        Assert.Equal(modelId, body.GetProperty("model").GetString());
        Assert.Equal(expected, body.TryGetProperty("fallbacks", out var fallbacks) && fallbacks.GetString() == "default");
        Assert.Equal(expected, request.Headers.TryGetValues("anthropic-beta", out var betas) && string.Join(",", betas).Contains("server-side-fallback"));
    }

    [Fact]
    public async Task Refusal_BecomesAPoliteAnswer()
    {
        var (model, _) = Setup(() => Message("", "refusal"));
        var answer = await Ask(model);
        Assert.Contains("không trả lời được", answer.Reply);
        Assert.Empty(answer.ProductIds);
    }

    [Fact]
    public async Task WrongKey_FailsOnce_WhileOverload_IsRetriedOnce()
    {
        var (wrongKey, api) = Setup(() => Error(HttpStatusCode.Unauthorized, "authentication_error"));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(wrongKey));
        Assert.Single(api.Seen);

        var (busy, busyApi) = Setup(() => Error((HttpStatusCode)529, "overloaded_error"));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(busy));
        Assert.Equal(2, busyApi.Seen.Count);
    }

    [Theory]
    [InlineData("""{"reply":"Đang nói dở""", "max_tokens")]
    [InlineData("""{"reply":" ","productIds":[],"contactShop":false}""", "end_turn")]
    [InlineData("", "end_turn")]
    public async Task UnreadableAnswer_IsAFailure(string text, string stopReason)
    {
        var (model, _) = Setup(() => Message(text, stopReason));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(model));
    }

    [Fact]
    public async Task NetworkError_IsAFailure()
    {
        var (model, _) = Setup(() => throw new HttpRequestException("mất mạng"));
        await Assert.ThrowsAsync<AssistantModelException>(() => Ask(model));
    }
}
