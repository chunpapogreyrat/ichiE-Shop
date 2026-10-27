namespace IchiEShop.Application.Interfaces.Services;

/// <summary>
/// Phát sự kiện cho service khác (microservice). Bản cài đặt ghi vào Transactional Outbox: sự kiện chỉ được gửi khi
/// SaveChanges của cùng request/consumer thành công — nên gọi TRƯỚC lần SaveChanges lưu thay đổi nghiệp vụ tương ứng.
/// </summary>
public interface IIntegrationEvents
{
    Task PublishAsync<T>(T message) where T : class;
}
