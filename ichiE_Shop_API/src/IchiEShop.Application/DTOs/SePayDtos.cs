using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace IchiEShop.Application.DTOs;

/// <summary>Web MVC hỏi thông tin chuyển khoản (mã QR) / trạng thái của một đơn "Chuyển khoản ngân hàng".</summary>
public class BankTransferRequestDto
{
    /// <summary>SĐT người nhận — khách vãng lai dùng để chứng minh là chủ đơn.</summary>
    [StringLength(20)]
    public string? Phone { get; set; }
}

/// <summary>Thông tin để khách chuyển khoản + trạng thái đơn.</summary>
public class BankTransferInfoDto
{
    /// <summary>SePay đã cấu hình — false thì view giữ kiểu cũ (admin xác nhận tay).</summary>
    public bool Configured { get; set; }
    public bool Paid { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string? BankName { get; set; }
    public string? AccountNumber { get; set; }
    public string? AccountName { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Nội dung chuyển khoản khách phải ghi (= mã đơn).</summary>
    public string Content { get; set; } = string.Empty;
    public string? QrUrl { get; set; }
    /// <summary>Lần chuyển gần nhất bị thiếu tiền (hiện cho khách biết).</summary>
    public string? Notice { get; set; }
}

/// <summary>Một giao dịch trong API v2 của SePay (chỉ các trường dùng tới).</summary>
public class SePayTransaction
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("transaction_date")] public string? TransactionDate { get; set; }
    [JsonPropertyName("account_number")] public string? AccountNumber { get; set; }
    [JsonPropertyName("transfer_type")] public string? TransferType { get; set; }
    [JsonPropertyName("amount_in")] public long AmountIn { get; set; }
    [JsonPropertyName("transaction_content")] public string? Content { get; set; }
    [JsonPropertyName("reference_number")] public string? ReferenceNumber { get; set; }
    [JsonPropertyName("bank_brand_name")] public string? BankBrandName { get; set; }
}

public class SePayTransactionPage
{
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("data")] public List<SePayTransaction> Data { get; set; } = new();
    [JsonPropertyName("meta")] public SePayMeta? Meta { get; set; }
}

public class SePayMeta
{
    [JsonPropertyName("pagination")] public SePayPagination? Pagination { get; set; }
}

public class SePayPagination
{
    [JsonPropertyName("has_more")] public bool HasMore { get; set; }
}
