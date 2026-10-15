using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.DTOs.Common;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

public class OrderService : IOrderService
{
    private static readonly Dictionary<string, string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Pending"]    = "Chờ xử lý",
        ["Confirmed"]  = "Đã xác nhận & đóng gói",
        ["Delivering"] = "Đang giao hàng",
        ["Completed"]  = "Hoàn thành",
        ["Cancelled"]  = "Đã hủy"
    };

    private readonly IUnitOfWork _uow;
    private readonly ICouponService _couponService;

    public OrderService(IUnitOfWork uow, ICouponService couponService)
    {
        _uow = uow;
        _couponService = couponService;
    }

    public async Task<OrderDto> CreateAsync(CreateOrderDto dto)
    {
        if (dto.Items is null || dto.Items.Count == 0)
            throw new BusinessException("Giỏ hàng trống.");
        // Chỉ nhận 4 phương thức của trang Thanh toán — trước đây API lưu nguyên mọi chuỗi client gửi (vd "XYZ").
        var paymentMethod = PaymentMethods.Normalize(dto.PaymentMethod)
            ?? throw new BusinessException("Phương thức thanh toán không hợp lệ.");

        await _uow.BeginTransactionAsync();
        try
        {
            var productRepo = _uow.Repository<Product>();
            var orderItems = new List<OrderItem>();
            decimal subtotal = 0;

            foreach (var line in dto.Items)
            {
                if (line.Quantity < 1)
                    throw new BusinessException("Số lượng sản phẩm không hợp lệ.");

                var product = await productRepo.Entities
                    .Include(p => p.Variants)
                    .Include(p => p.Images)
                    .FirstOrDefaultAsync(p => p.Id == line.ProductId);
                if (product is null)
                    throw new BusinessException($"Sản phẩm #{line.ProductId} không tồn tại.");

                var image = product.Images.Where(i => i.IsPrimary).Select(i => i.ImageUrl).FirstOrDefault()
                            ?? product.Images.OrderBy(i => i.Position).Select(i => i.ImageUrl).FirstOrDefault();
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
                        if (variant.StockQuantity < line.Quantity)
                            throw new BusinessException($"'{product.Name} — {variantName}' không đủ tồn kho.");
                        unitPrice = VariantPricing.Effective(variant.Price, variant.SalePrice, product.Price, product.SalePrice);
                        sku = variant.SKU ?? product.SKU;
                        image = variant.ImageUrl ?? image;
                        variant.StockQuantity -= line.Quantity;
                    }
                    else
                    {
                        if (activeVariants.Count > 0)
                            throw new BusinessException($"Vui lòng chọn phiên bản cho '{product.Name}'.");
                        if (product.StockQuantity < line.Quantity)
                            throw new BusinessException($"Sản phẩm '{product.Name}' không đủ tồn kho.");
                        unitPrice = product.SalePrice ?? product.Price;
                    }
                    product.StockQuantity -= line.Quantity;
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
                if (couponResult.Valid)
                {
                    discount = couponResult.DiscountAmount;
                    var code = dto.CouponCode.Trim();
                    coupon = await _uow.Repository<Coupon>().Entities.FirstOrDefaultAsync(c => c.Code == code);
                    if (coupon is not null)
                    {
                        coupon.UsedCount += 1;
                        await _uow.Repository<Coupon>().UpdateAsync(coupon, saveChanges: false);
                    }
                }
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
            await _uow.CommitTransactionAsync();

            return MapToDto(order);
        }
        catch
        {
            await _uow.RollbackTransactionAsync();
            throw;
        }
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

    private static bool CanView(Order order, OrderViewer viewer)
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
        if (!string.IsNullOrWhiteSpace(query.Status))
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

        var wasCancelled = order.OrderStatus == "Cancelled";
        if (wasCancelled && newStatus != "Cancelled")
            throw new BusinessException("Đơn đã hủy không thể mở lại (tồn kho đã được hoàn trả). Hãy tạo đơn mới.");
        if (wasCancelled) return MapToDto(order);

        if (newStatus == "Cancelled")
            await ReleaseInventoryAsync(order);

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

        await ReleaseInventoryAsync(order);

        order.OrderStatus = "Cancelled";
        order.UpdatedAt = DateTime.UtcNow;
        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        order.Histories.Add(new OrderStatusHistory
        {
            Status = AllowedStatuses["Cancelled"],
            Note = trimmed is null ? "Khách hàng hủy đơn" : "Khách hàng hủy đơn: " + trimmed,
            IsEstimated = false,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = "Khách hàng"
        });

        await _uow.SaveChangesAsync();
        return MapToDto(order);
    }

    /// <summary>
    /// Hoàn tồn kho / lượt bán / lượt dùng coupon mà <see cref="CreateAsync"/> đã trừ. Chỉ sửa entity đang được theo dõi;
    /// người gọi phải SaveChanges một lần (cùng thay đổi trạng thái đơn) để việc hoàn kho là nguyên tử.
    /// </summary>
    private async Task ReleaseInventoryAsync(Order order)
    {
        var productIds = order.Items.Where(i => i.ProductId.HasValue).Select(i => i.ProductId!.Value).Distinct().ToList();
        if (productIds.Count > 0)
        {
            // IgnoreQueryFilters: sản phẩm đã xóa mềm vẫn được hoàn số lượng.
            var products = await _uow.Repository<Product>().Entities.IgnoreQueryFilters()
                .Include(p => p.Variants)
                .Where(p => productIds.Contains(p.Id)).ToListAsync();
            foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product is null) continue;
                product.SoldCount = Math.Max(0, product.SoldCount - item.Quantity);
                if (item.ConsignmentItemId.HasValue) continue;   // hàng 2nd: không đụng tồn kho hàng mới (trả món ở dưới)

                product.StockQuantity += item.Quantity;
                // Biến thể đã bị xóa sau khi bán thì chỉ hoàn vào tồn của sản phẩm.
                var variant = item.VariantId.HasValue ? product.Variants.FirstOrDefault(v => v.Id == item.VariantId.Value) : null;
                if (variant is not null) variant.StockQuantity += item.Quantity;
            }
        }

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

    private static OrderDto MapToDto(Order o) => new()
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
