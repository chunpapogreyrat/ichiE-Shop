using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Services.Mappings;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class OrderService : IOrderService
{
    private static readonly Dictionary<string, string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        [OrderStatuses.Pending]    = "Chờ xử lý",
        [OrderStatuses.Confirmed]  = "Đã xác nhận & đóng gói",
        [OrderStatuses.Delivering] = "Đang giao hàng",
        [OrderStatuses.Completed]  = "Hoàn thành",
        [OrderStatuses.Cancelled]  = "Đã hủy"
    };

    /// <summary>Ghi lịch sử khi kho đã giữ hàng cho đơn (saga đặt hàng — microservice G3).</summary>
    public const string StockReservedLabel = "Kho đã giữ hàng";
    private const string InventoryActor = "Hệ thống (kho)";
    private const string UnpaidActor = "Hệ thống (quá hạn thanh toán)";

    /// <summary>Khách vừa mở cổng thanh toán trong khoảng này thì chưa hủy đơn: có thể đang trả tiền (cổng cho tối đa 60 phút).</summary>
    private static readonly TimeSpan PayingGrace = TimeSpan.FromMinutes(90);

    private readonly IUnitOfWork _uow;
    private readonly ICouponService _couponService;
    private readonly IIntegrationEvents _events;
    private readonly UnpaidOrderPolicy _unpaid;

    public OrderService(IUnitOfWork uow, ICouponService couponService, IIntegrationEvents events, UnpaidOrderPolicy? unpaid = null)
    {
        _uow = uow;
        _couponService = couponService;
        _events = events;
        _unpaid = unpaid ?? new UnpaidOrderPolicy(new OrderOptions(), new SePayOptions());
    }

    public async Task<OrderDto> CreateAsync(CreateOrderDto dto)
    {
        if (await FindByRequestIdAsync(dto.RequestId) is { } already) return already;
        if (dto.Items is null || dto.Items.Count == 0)
            throw new BusinessException("Giỏ hàng trống.");
        // Chỉ nhận 4 phương thức của trang Thanh toán — trước đây API lưu nguyên mọi chuỗi client gửi (vd "XYZ").
        var paymentMethod = PaymentMethods.Normalize(dto.PaymentMethod)
            ?? throw new BusinessException("Phương thức thanh toán không hợp lệ.");

        await _uow.BeginTransactionAsync();
        try
        {
            // Bản sao danh mục (microservice G4): giá, biến thể, ảnh lấy từ CatalogProducts — dữ liệu gốc ở Catalog service.
            var productRepo = _uow.Repository<CatalogProduct>();
            var orderItems = new List<OrderItem>();
            decimal subtotal = 0;

            foreach (var line in dto.Items)
            {
                if (line.Quantity < 1)
                    throw new BusinessException("Số lượng sản phẩm không hợp lệ.");

                var product = await productRepo.Entities
                    .Include(p => p.Variants)
                    .FirstOrDefaultAsync(p => p.Id == line.ProductId);
                if (product is null)
                    throw new BusinessException($"Sản phẩm #{line.ProductId} không tồn tại.");

                var image = product.PrimaryImageUrl;
                decimal unitPrice;
                string? sku = product.SKU, variantName = null;

                if (line.ConsignmentItemId.HasValue)
                {
                    // Hàng cũ = 1 món Chợ 2nd đang bán gắn với đúng sản phẩm này; đặt xong chuyển "Sold" để không ai mua trùng.
                    if (line.Quantity != 1)
                        throw new BusinessException("Hàng 2nd chỉ có 1 chiếc cho mỗi món.");
                    var used = await _uow.Repository<ConsignmentItem>().Entities.Include(c => c.Images)
                        .FirstOrDefaultAsync(c => c.Id == line.ConsignmentItemId.Value);
                    if (used is null || used.Status != "Selling" || used.UsedPrice is null || used.BaseProductSlug != product.Slug)
                        throw new BusinessException($"Món 2nd của '{product.Name}' không còn bán (có thể vừa có người mua).");
                    unitPrice = used.UsedPrice.Value;
                    variantName = "Hàng 2nd · " + (string.IsNullOrWhiteSpace(used.ConditionLabel) ? used.Condition : used.ConditionLabel);
                    sku = null;
                    image = used.Images.OrderBy(i => i.Position).Select(i => i.ImageUrl).FirstOrDefault() ?? image;
                    used.Status = "Sold";
                    used.UpdatedAt = DateTime.UtcNow;
                    product.SoldCount += 1;   // món ký gửi không trừ tồn kho hàng mới
                }
                else
                {
                    var activeVariants = product.Variants.Where(v => v.IsActive).ToList();
                    if (line.VariantId.HasValue)
                    {
                        var variant = activeVariants.FirstOrDefault(v => v.Id == line.VariantId.Value)
                            ?? throw new BusinessException($"Phiên bản đã chọn của '{product.Name}' không còn bán.");
                        variantName = VariantPricing.Label(variant.Edition, variant.Color);
                        // Kiểm nhanh trên bản sao tồn (báo lỗi ngay cho khách); Inventory mới là nơi quyết định và trừ tồn.
                        if (variant.StockQuantity < line.Quantity)
                            throw new BusinessException($"'{product.Name} — {variantName}' không đủ tồn kho.");
                        unitPrice = VariantPricing.Effective(variant.Price, variant.SalePrice, product.Price, product.SalePrice);
                        sku = variant.SKU ?? product.SKU;
                        image = variant.ImageUrl ?? image;
                    }
                    else
                    {
                        if (activeVariants.Count > 0)
                            throw new BusinessException($"Vui lòng chọn phiên bản cho '{product.Name}'.");
                        if (product.StockQuantity < line.Quantity)
                            throw new BusinessException($"Sản phẩm '{product.Name}' không đủ tồn kho.");
                        unitPrice = product.SalePrice ?? product.Price;
                    }
                    product.SoldCount += line.Quantity;
                }

                subtotal += unitPrice * line.Quantity;
                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    VariantId = line.ConsignmentItemId.HasValue ? null : line.VariantId,
                    ConsignmentItemId = line.ConsignmentItemId,
                    VariantName = variantName,
                    SKU = sku,
                    ImageUrl = image,
                    Quantity = line.Quantity,
                    UnitPrice = unitPrice
                });

                await productRepo.UpdateAsync(product, saveChanges: false);
            }

            // Phí vận chuyển tính theo phương thức đã chọn (Sprint B3, vá R5 — trước đây luôn tính như tiêu chuẩn dù chọn hỏa tốc).
            decimal shippingFee = ShippingMethods.CalculateFee(dto.ShippingMethod, subtotal);

            decimal discount = 0;
            Coupon? coupon = null;
            if (!string.IsNullOrWhiteSpace(dto.CouponCode))
            {
                var couponResult = await _couponService.ValidateAsync(dto.CouponCode, subtotal);
                // Mã vừa hết hạn / hết lượt: dừng lại và nói rõ. Bỏ qua mã rồi vẫn tạo đơn là bắt khách trả cao hơn số vừa xem.
                if (!couponResult.Valid)
                    throw new BusinessException($"{couponResult.Message} Đơn chưa được tạo.");
                discount = couponResult.DiscountAmount;
                var code = dto.CouponCode.Trim();
                coupon = await _uow.Repository<Coupon>().Entities.FirstAsync(c => c.Code == code);
                coupon.UsedCount += 1;
                await _uow.Repository<Coupon>().UpdateAsync(coupon, saveChanges: false);
            }

            var grandTotal = subtotal + shippingFee - discount;

            var order = new Order
            {
                OrderCode = await GenerateOrderCodeAsync(),
                UserId = string.IsNullOrWhiteSpace(dto.UserId) ? null : dto.UserId,
                CouponId = coupon?.Id,
                RecipientName = dto.RecipientName,
                RecipientEmail = dto.RecipientEmail,
                RecipientPhone = dto.RecipientPhone,
                ShippingAddress = dto.ShippingAddress,
                Province = dto.Province,
                District = dto.District,
                Ward = dto.Ward,
                Subtotal = subtotal,
                ShippingFee = shippingFee,
                DiscountAmount = discount,
                GrandTotal = grandTotal,
                PaymentMethod = paymentMethod,
                PaymentStatus = "Unpaid",
                OrderStatus = "Pending",
                ShippingMethod = dto.ShippingMethod,
                Note = dto.Note,
                RequestId = string.IsNullOrWhiteSpace(dto.RequestId) ? null : dto.RequestId,
                CreatedAt = DateTime.UtcNow,
                Items = orderItems,
                Histories = new List<OrderStatusHistory>
                {
                    new OrderStatusHistory
                    {
                        Status = "Đã đặt hàng",
                        Note = "Đơn hàng được tạo",
                        IsEstimated = false,
                        ChangedAt = DateTime.UtcNow,
                        ChangedBy = string.IsNullOrWhiteSpace(dto.UserId) ? "Khách vãng lai" : "Khách hàng"
                    }
                }
            };

            await _uow.Repository<Order>().InsertAsync(order, saveChanges: false);
            await _uow.SaveChangesAsync();   // cần Id đơn cho sự kiện

            // Saga đặt hàng (microservice G3): yêu cầu Inventory giữ hàng. Ghi vào outbox trong CÙNG giao dịch với đơn —
            // đơn lưu được thì chắc chắn có sự kiện; Inventory trả StockReserved / StockReservationFailed.
            await _events.PublishAsync(SalesEvent(order, +1));   // Catalog cộng lượt bán (sắp "Bán chạy")
            var stockLines = StockLines(order);
            if (stockLines.Count > 0)
                await _events.PublishAsync(new OrderPlaced
                {
                    OrderId = order.Id, OrderCode = order.OrderCode, Lines = stockLines, PlacedAt = order.CreatedAt
                });
            // Thư xác nhận đơn — cũng qua outbox để khách không phải chờ máy chủ thư.
            await _events.PublishAsync(new OrderMailRequested
            {
                OrderId = order.Id, Kind = OrderMailRequested.Placed, RequestedAt = order.CreatedAt
            });
            await _uow.CommitTransactionAsync();

            return MapToDto(order);
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            // Hai yêu cầu cùng mã chạy song song: bên sau vướng chỉ mục RequestId, RowVersion hoặc món 2nd vừa bán cho chính
            // đơn kia. Đơn của lần bấm này đã có rồi thì trả đơn đó, không báo lỗi cho khách.
            if (await FindByRequestIdAsync(dto.RequestId) is { } created) return created;
            throw;
        }
    }

    private async Task<OrderDto?> FindByRequestIdAsync(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId)) return null;
        var order = await _uow.Repository<Order>().Entities.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.RequestId == requestId);
        return order is null ? null : MapToDto(order);
    }

    public async Task<OrderDto?> GetByCodeAsync(string orderCode, OrderViewer viewer)
    {
        var order = await _uow.Repository<Order>().Entities.AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order is null || !CanView(order, viewer)) return null;
        return MapToDto(order);
    }

    /// <summary>Ai được xem/thao tác trên đơn: nhân viên, chủ đơn đăng nhập, hoặc người biết đúng SĐT người nhận (dùng chung với VnPayService).</summary>
    internal static bool CanView(Order order, OrderViewer viewer)
    {
        if (viewer.IsStaff) return true;
        if (viewer.UserId is not null && order.UserId == viewer.UserId) return true;

        // Khách vãng lai (hoặc người khác) phải chứng minh biết SĐT người nhận của chính đơn này.
        var given = NormalizePhone(viewer.Phone);
        return given.Length >= 8 && given == NormalizePhone(order.RecipientPhone);
    }

    /// <summary>Chỉ giữ chữ số; đầu số quốc tế 84 quy về 0 để "+84 909 123 456" và "0909123456" là một.</summary>
    internal static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        return digits.StartsWith("84") && digits.Length >= 11 ? "0" + digits[2..] : digits;
    }

    public async Task<IReadOnlyList<OrderSummaryDto>> GetByUserAsync(string userId)
    {
        var rows = await _uow.Repository<Order>().Entities.AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryDto
            {
                Id = o.Id,
                OrderCode = o.OrderCode,
                GrandTotal = o.GrandTotal,
                OrderStatus = o.OrderStatus,
                CreatedAt = o.CreatedAt,
                ItemCount = o.Items.Count
            })
            .ToListAsync();
        return rows;
    }

    public async Task<PagedResult<OrderAdminListDto>> GetPagedAsync(OrderQueryParams query)
    {
        var q = _uow.Repository<Order>().Entities.AsNoTracking();
        if (query.Status == PaymentStatuses.NeedsRefundFilter)
            q = q.Where(o => o.OrderStatus == PaymentStatuses.CancelledOrder && o.PaymentStatus == PaymentStatuses.Paid);
        else if (query.Status == PaymentStatuses.Refunded)
            q = q.Where(o => o.PaymentStatus == PaymentStatuses.Refunded);
        else if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(o => o.OrderStatus == query.Status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(o => o.OrderCode.Contains(s) || o.RecipientName.Contains(s) || o.RecipientPhone.Contains(s));
        }
        q = q.OrderByDescending(o => o.CreatedAt);
        var total = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var size = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        var items = await q.Skip((page - 1) * size).Take(size).Select(o => new OrderAdminListDto
        {
            Id = o.Id,
            OrderCode = o.OrderCode,
            RecipientName = o.RecipientName,
            RecipientPhone = o.RecipientPhone,
            GrandTotal = o.GrandTotal,
            PaymentStatus = o.PaymentStatus,
            OrderStatus = o.OrderStatus,
            ItemCount = o.Items.Count,
            CreatedAt = o.CreatedAt
        }).ToListAsync();

        return new PagedResult<OrderAdminListDto>
        {
            Items = items,
            Page = page,
            PageSize = size,
            TotalItems = total
        };
    }

    public async Task<OrderDto?> UpdateStatusAsync(string orderCode, string newStatus, string? note, string? changedBy = null)
    {
        if (!AllowedStatuses.ContainsKey(newStatus))
            throw new BusinessException("Trạng thái không hợp lệ.");

        var order = await _uow.Repository<Order>().Entities
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.OrderCode == orderCode);

        if (order is null) return null;

        // Chuẩn hóa về đúng khóa (client có thể gửi "cancelled"): so sánh/gán bằng giá trị chuẩn.
        newStatus = AllowedStatuses.Keys.First(k => k.Equals(newStatus, StringComparison.OrdinalIgnoreCase));

        // Bấm lại đúng trạng thái đang có: không ghi thêm lịch sử, không gửi thêm thư.
        if (order.OrderStatus == newStatus) return MapToDto(order);
        if (!OrderStatuses.CanChange(order.OrderStatus, newStatus))
            throw new BusinessException(order.OrderStatus switch
            {
                OrderStatuses.Cancelled => "Đơn đã hủy không thể mở lại (hàng đã được trả về kho). Hãy tạo đơn mới.",
                OrderStatuses.Completed => "Đơn đã hoàn thành, không đổi trạng thái được nữa.",
                _ => $"Đơn đang ở bước \"{AllowedStatuses.GetValueOrDefault(order.OrderStatus, order.OrderStatus)}\", không lùi về \"{AllowedStatuses[newStatus]}\" được."
            });

        if (newStatus == OrderStatuses.Cancelled)
        {
            await CancelAsync(order, string.IsNullOrWhiteSpace(note) ? AllowedStatuses[newStatus] : note.Trim(), Actor(changedBy), cancelReason: null);
            return MapToDto(order);
        }

        order.OrderStatus = newStatus;
        order.UpdatedAt = DateTime.UtcNow;
        order.Histories.Add(new OrderStatusHistory
        {
            Status = AllowedStatuses[newStatus],
            Note = string.IsNullOrWhiteSpace(note) ? AllowedStatuses[newStatus] : note.Trim(),
            IsEstimated = false,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = Actor(changedBy)
        });

        // Đơn COD giao thành công nghĩa là shipper đã thu tiền → tự đánh dấu đã thanh toán (R8).
        if (newStatus == "Completed" && order.PaymentStatus != PaymentPaid
            && string.Equals(order.PaymentMethod, PaymentMethods.Cod, StringComparison.OrdinalIgnoreCase))
        {
            order.PaymentStatus = PaymentPaid;
            order.Histories.Add(new OrderStatusHistory
            {
                Status = PaymentConfirmedLabel,
                Note = "Đã thu tiền COD khi giao hàng",
                IsEstimated = false,
                ChangedAt = DateTime.UtcNow,
                ChangedBy = Actor(changedBy)
            });
        }

        // Thư báo đổi trạng thái (xác nhận, đang giao, hoàn tất) — ghi vào outbox cùng giao dịch với đơn.
        await _events.PublishAsync(new OrderMailRequested
        {
            OrderId = order.Id, Kind = OrderMailRequested.StatusChanged,
            OrderStatus = newStatus, RequestedAt = DateTime.UtcNow
        });
        await _uow.SaveChangesAsync();
        return MapToDto(order);
    }

    private const string PaymentPaid = "Paid";
    private const string PaymentConfirmedLabel = "Đã xác nhận thanh toán";

    private static string Actor(string? changedBy) => string.IsNullOrWhiteSpace(changedBy) ? "Hệ thống" : changedBy.Trim();

    public async Task<OrderDto?> ConfirmPaymentAsync(string orderCode, string? note, string? changedBy)
    {
        var order = await _uow.Repository<Order>().Entities
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order is null) return null;

        if (order.OrderStatus == "Cancelled")
            throw new BusinessException("Đơn đã hủy, không xác nhận thanh toán được.");
        if (order.PaymentStatus == PaymentPaid)
            throw new BusinessException("Đơn này đã được xác nhận thanh toán trước đó.");

        order.PaymentStatus = PaymentPaid;
        order.UpdatedAt = DateTime.UtcNow;
        order.Histories.Add(new OrderStatusHistory
        {
            Status = PaymentConfirmedLabel,
            Note = string.IsNullOrWhiteSpace(note) ? $"Đã nhận thanh toán ({order.PaymentMethod})" : note.Trim(),
            IsEstimated = false,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = Actor(changedBy)
        });

        // Khách trả trước đang chờ shop xác nhận tiền → báo như khi cổng thanh toán tự xác nhận. COD trả tận tay, không cần thư.
        if (!string.Equals(order.PaymentMethod, PaymentMethods.Cod, StringComparison.OrdinalIgnoreCase))
            await _events.PublishAsync(new OrderMailRequested
            {
                OrderId = order.Id, Kind = OrderMailRequested.PaymentReceived, RequestedAt = DateTime.UtcNow
            });
        await _uow.SaveChangesAsync();
        return MapToDto(order);
    }

    public const string RefundedLabel = "Đã hoàn tiền";

    public async Task<OrderDto?> MarkRefundedAsync(string orderCode, string? note, string? changedBy)
    {
        if (string.IsNullOrWhiteSpace(note))
            throw new BusinessException("Nhập mã giao dịch hoặc cách hoàn tiền để đối chiếu về sau.");

        var order = await _uow.Repository<Order>().Entities
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order is null) return null;

        if (order.OrderStatus != PaymentStatuses.CancelledOrder)
            throw new BusinessException("Chỉ ghi nhận hoàn tiền cho đơn đã hủy.");
        if (order.PaymentStatus == PaymentStatuses.Refunded)
            throw new BusinessException("Đơn này đã được ghi nhận hoàn tiền trước đó.");
        if (order.PaymentStatus != PaymentStatuses.Paid)
            throw new BusinessException("Đơn này chưa nhận tiền nên không có gì để hoàn.");

        order.PaymentStatus = PaymentStatuses.Refunded;
        order.UpdatedAt = DateTime.UtcNow;
        order.Histories.Add(new OrderStatusHistory
        {
            Status = RefundedLabel,
            Note = note.Trim(),
            IsEstimated = false,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = Actor(changedBy)
        });
        await _events.PublishAsync(new OrderMailRequested
        {
            OrderId = order.Id, Kind = OrderMailRequested.Refunded, RequestedAt = DateTime.UtcNow
        });
        await _uow.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task<OrderDto?> CancelByCustomerAsync(string orderCode, string userId, string? reason)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;

        var order = await _uow.Repository<Order>().Entities
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.OrderCode == orderCode && o.UserId == userId);
        if (order is null) return null;

        if (order.OrderStatus != "Pending")
            throw new BusinessException("Chỉ có thể tự hủy đơn khi đơn đang chờ xử lý. Vui lòng liên hệ cửa hàng để được hỗ trợ.");

        await CancelAsync(order, string.IsNullOrWhiteSpace(reason) ? "Khách hàng hủy đơn" : "Khách hàng hủy đơn: " + reason.Trim(),
            "Khách hàng", OrderMailRequested.CancelledByCustomer);
        return MapToDto(order);
    }

    /// <summary>
    /// Hủy đơn: hoàn lại mọi thứ đơn đã giữ, ghi lịch sử, gửi thư báo khách — lưu một lần. Mọi đường hủy (admin, khách, kho hết
    /// hàng, quá hạn trả tiền) đều đi qua đây nên không đường nào quên báo khách.
    /// </summary>
    private async Task CancelAsync(Order order, string note, string actor, string? cancelReason, bool notifyInventory = true)
    {
        await ReleaseInventoryAsync(order, notifyInventory);
        var now = DateTime.UtcNow;
        order.OrderStatus = OrderStatuses.Cancelled;
        order.UpdatedAt = now;
        order.Histories.Add(new OrderStatusHistory
        {
            Status = AllowedStatuses[OrderStatuses.Cancelled], Note = note, IsEstimated = false, ChangedAt = now, ChangedBy = actor
        });
        await _events.PublishAsync(new OrderMailRequested
        {
            OrderId = order.Id, Kind = OrderMailRequested.StatusChanged, OrderStatus = OrderStatuses.Cancelled,
            CancelReason = cancelReason, RequestedAt = now
        });
        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<int>> FindExpiredUnpaidAsync(int take = 50)
    {
        if (!_unpaid.Enabled) return [];
        return await ExpiredUnpaid(DateTime.UtcNow).OrderBy(o => o.CreatedAt).Select(o => o.Id).Take(take).ToListAsync();
    }

    public async Task<bool> CancelExpiredUnpaidAsync(int orderId)
    {
        if (!_unpaid.Enabled) return false;
        // Đọc lại với đủ điều kiện: tiền có thể vừa về giữa lúc liệt kê và lúc hủy. Về đúng lúc lưu thì RowVersion chặn lại.
        var order = await ExpiredUnpaid(DateTime.UtcNow)
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return false;
        await CancelAsync(order, $"Chưa thanh toán sau {_unpaid.HoldHours} giờ — đơn tự hủy, hàng trả về kho",
            UnpaidActor, OrderMailRequested.Unpaid);
        return true;
    }

    private IQueryable<Order> ExpiredUnpaid(DateTime now)
    {
        var createdBefore = _unpaid.ExpiredBefore(now);
        var payingSince = now - PayingGrace;
        var methods = _unpaid.Methods;
        var payments = _uow.Repository<PaymentTransaction>().Entities;
        return _uow.Repository<Order>().Entities.Where(o =>
            o.PaymentStatus == PaymentStatuses.Unpaid && o.OrderStatus == OrderStatuses.Pending
            && o.CreatedAt < createdBefore && methods.Contains(o.PaymentMethod)
            // Vừa mở cổng thanh toán (có thể đang trả tiền), hoặc đã chuyển khoản một phần → để admin xử lý.
            && !payments.Any(t => t.OrderId == o.Id
                && ((t.Status == PaymentTransaction.StatusPending && t.CreatedAt > payingSince)
                    || t.Status == PaymentTransaction.StatusSucceeded || t.ResponseCode == SePayService.ShortCode)));
    }

    /// <summary>
    /// Hoàn lượt bán / món 2nd / lượt dùng coupon mà <see cref="CreateAsync"/> đã dùng, và (nếu <paramref name="notifyInventory"/>)
    /// phát <c>OrderCancelled</c> để Inventory trả phần hàng đã giữ. Chỉ sửa entity đang được theo dõi + ghi outbox; người gọi
    /// phải SaveChanges một lần (cùng thay đổi trạng thái đơn) để việc hoàn là nguyên tử.
    /// </summary>
    private async Task ReleaseInventoryAsync(Order order, bool notifyInventory = true)
    {
        var productIds = order.Items.Where(i => i.ProductId.HasValue).Select(i => i.ProductId!.Value).Distinct().ToList();
        if (productIds.Count > 0)
        {
            // IgnoreQueryFilters: sản phẩm đã xóa mềm vẫn được hoàn lượt bán.
            var products = await _uow.Repository<CatalogProduct>().Entities.IgnoreQueryFilters()
                .Where(p => productIds.Contains(p.Id)).ToListAsync();
            foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product is null) continue;
                product.SoldCount = Math.Max(0, product.SoldCount - item.Quantity);
            }
        }

        await _events.PublishAsync(SalesEvent(order, -1));   // Catalog trừ lượt bán

        // Tồn kho hàng mới do Inventory trả (microservice G3) — nó biết đơn này đã được giữ hàng hay chưa.
        if (notifyInventory && StockLines(order).Count > 0)
            await _events.PublishAsync(new OrderCancelled { OrderId = order.Id, OrderCode = order.OrderCode, CancelledAt = DateTime.UtcNow });

        // Món Chợ 2nd của đơn bị hủy quay lại trạng thái đang bán.
        var usedIds = order.Items.Where(i => i.ConsignmentItemId.HasValue).Select(i => i.ConsignmentItemId!.Value).ToList();
        if (usedIds.Count > 0)
        {
            var usedItems = await _uow.Repository<ConsignmentItem>().Entities.Where(c => usedIds.Contains(c.Id)).ToListAsync();
            foreach (var used in usedItems.Where(c => c.Status == "Sold"))
            {
                used.Status = "Selling";
                used.UpdatedAt = DateTime.UtcNow;
            }
        }

        if (order.CouponId.HasValue)
        {
            var coupon = await _uow.Repository<Coupon>().Entities.FirstOrDefaultAsync(c => c.Id == order.CouponId.Value);
            if (coupon is not null) coupon.UsedCount = Math.Max(0, coupon.UsedCount - 1);
        }
    }

    /// <summary>Lượt bán của đơn cho Catalog (mọi dòng có sản phẩm, kể cả hàng 2nd) — <paramref name="sign"/> +1 đặt, −1 hủy.</summary>
    private static ProductSalesChanged SalesEvent(Order order, int sign) => new()
    {
        OrderId = order.Id,
        Items = order.Items.Where(i => i.ProductId.HasValue)
            .Select(i => new ProductSalesDelta { ProductId = i.ProductId!.Value, QuantityDelta = sign * i.Quantity }).ToList(),
        ChangedAt = DateTime.UtcNow
    };

    /// <summary>Các dòng hàng MỚI của đơn (hàng 2nd ký gửi không qua kho).</summary>
    private static List<OrderLine> StockLines(Order order) => order.Items
        .Where(i => i.ProductId.HasValue && !i.ConsignmentItemId.HasValue)
        .Select(i => new OrderLine
        {
            ProductId = i.ProductId!.Value,
            VariantId = i.VariantId,
            Quantity = i.Quantity,
            DisplayName = string.IsNullOrWhiteSpace(i.VariantName) ? i.ProductName : $"{i.ProductName} — {i.VariantName}"
        }).ToList();

    public async Task OnStockReservedAsync(int orderId)
    {
        var order = await _uow.Repository<Order>().Entities.Include(o => o.Histories).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null || order.OrderStatus == "Cancelled") return;   // đã hủy: Inventory nhận OrderCancelled và tự trả hàng
        if (order.Histories.Any(h => h.Status == StockReservedLabel)) return;
        // Sửa cả dòng đơn (có RowVersion): hai thông điệp trùng xử lý cùng lúc → bên sau lỗi xung đột, được MassTransit thử
        // lại và thấy lịch sử đã có. Chỉ thêm dòng lịch sử thì không chạm khóa lạc quan của đơn → ghi trùng.
        order.UpdatedAt = DateTime.UtcNow;
        order.Histories.Add(new OrderStatusHistory
        {
            Status = StockReservedLabel,
            Note = "Kho đã trừ tồn cho toàn bộ sản phẩm của đơn",
            IsEstimated = false,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = InventoryActor
        });
        await _uow.SaveChangesAsync();
    }

    public async Task OnStockReservationFailedAsync(int orderId, string reason)
    {
        var order = await _uow.Repository<Order>().Entities
            .Include(o => o.Items)
            .Include(o => o.Histories)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null || OrderStatuses.IsFinal(order.OrderStatus)) return;

        // Kho không giữ được gì cho đơn này → không cần báo Inventory trả hàng.
        await CancelAsync(order, "Hết hàng — đơn tự hủy: " + reason, InventoryActor, OrderMailRequested.OutOfStock, notifyInventory: false);
    }

    private async Task<string> GenerateOrderCodeAsync()
    {
        var orderRepo = _uow.Repository<Order>();
        string code;
        do
        {
            // 6 chữ số ngẫu nhiên (900.000 mã/ngày) thay vì 4 — mã đơn không còn là thứ dễ đoán.
            code = "ICE" + DateTime.UtcNow.ToString("yyMMdd") + Random.Shared.Next(100000, 1000000);
        }
        while (await orderRepo.Entities.AnyAsync(o => o.OrderCode == code));
        return code;
    }

    private OrderDto MapToDto(Order o) => new()
    {
        Id = o.Id,
        OrderCode = o.OrderCode,
        RecipientName = o.RecipientName,
        RecipientPhone = o.RecipientPhone,
        ShippingAddress = o.ShippingAddress,
        Subtotal = o.Subtotal,
        ShippingFee = o.ShippingFee,
        DiscountAmount = o.DiscountAmount,
        GrandTotal = o.GrandTotal,
        PaymentMethod = o.PaymentMethod,
        PaymentStatus = o.PaymentStatus,
        OrderStatus = o.OrderStatus,
        ShippingMethod = o.ShippingMethod,
        CreatedAt = o.CreatedAt,
        PayBefore = _unpaid.PayBefore(o.PaymentMethod, o.PaymentStatus, o.OrderStatus, o.CreatedAt),
        Items = o.Items.Select(i => new OrderItemDto
        {
            ProductId = i.ProductId ?? 0,
            ProductName = i.ProductName,
            VariantId = i.VariantId,
            ConsignmentItemId = i.ConsignmentItemId,
            VariantName = i.VariantName,
            SKU = i.SKU,
            ImageUrl = i.ImageUrl,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            LineTotal = i.Quantity * i.UnitPrice
        }).ToList(),
        Histories = o.Histories.OrderBy(h => h.ChangedAt).Select(h => new OrderStatusHistoryDto
        {
            Status = h.Status,
            Note = h.Note,
            IsEstimated = h.IsEstimated,
            ChangedAt = h.ChangedAt,
            ChangedBy = h.ChangedBy
        }).ToList()
    };
}
