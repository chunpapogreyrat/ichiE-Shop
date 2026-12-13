using IchiEShop.Entity.Models;

namespace IchiEShop.Infrastructure.Seed;

/// <summary>
/// 5 trang tĩnh mẫu, tạo một lần khi bảng còn trống (kể cả DB đã có dữ liệu từ trước — không phụ thuộc seed-catalog.sql).
/// Nội dung CHỈ dựa trên thông tin shop đang công bố trên web (phí ship, đổi trả 7 ngày, giờ hỗ trợ, Zalo, email,
/// phương thức thanh toán, hủy đơn) — chủ shop cần đọc lại và sửa cho đúng thực tế trong Admin → Trang tĩnh.
/// </summary>
internal static class StaticPageDefaults
{
    /// <summary>Người sửa cuối của trang chưa ai đụng tới — admin lưu trang thì ghi tên admin vào đây.</summary>
    public const string SampleAuthor = "Hệ thống (mẫu)";

    public static IReadOnlyList<StaticPage> All(DateTime now) => new[]
    {
        Page(1, "huong-dan-mua-hang", "Hướng dẫn mua hàng", "Các bước đặt hàng tại ichiE Shop, từ chọn sản phẩm đến nhận hàng.", now, """
## 1. Chọn sản phẩm
- Tìm sản phẩm bằng ô tìm kiếm hoặc bộ lọc theo danh mục, thương hiệu, series, khoảng giá.
- Ở trang chi tiết, chọn **phiên bản / màu** (nếu có) hoặc **hàng cũ** (Chợ 2nd), chọn số lượng rồi bấm **Thêm vào giỏ**.

## 2. Kiểm tra giỏ hàng
Mở giỏ hàng để tăng/giảm số lượng, xóa sản phẩm và áp mã giảm giá. Bạn không cần đăng nhập để thêm vào giỏ.

## 3. Thanh toán
- Nhập họ tên, số điện thoại, tỉnh/thành, phường/xã và địa chỉ nhận hàng (đã đăng nhập thì chọn nhanh từ sổ địa chỉ).
- Chọn phương thức vận chuyển và phương thức thanh toán, rồi bấm **Đặt hàng ngay**.

## 4. Theo dõi đơn hàng
- Đã đăng nhập: xem ở **Tài khoản → Đơn hàng của tôi**.
- Không đăng nhập: dùng mục **Theo dõi đơn hàng** trong khung hỗ trợ (góc phải màn hình), nhập mã đơn và số điện thoại nhận hàng.
- Đơn còn ở trạng thái **Chờ xác nhận** có thể tự hủy trong trang chi tiết đơn.
"""),
        Page(2, "chinh-sach-van-chuyen", "Chính sách vận chuyển", "Phương thức giao hàng và phí vận chuyển.", now, """
## Phương thức và phí
- **Giao hàng tiêu chuẩn:** 30.000đ. **Miễn phí** cho đơn từ 500.000đ (tính trên tạm tính trước giảm giá).
- **Giao hàng hỏa tốc:** 55.000đ, luôn tính phí.

Phí vận chuyển được tính tự động ở bước thanh toán theo phương thức bạn chọn.

## Thời gian xử lý
Đơn hàng được xác nhận và đóng gói rồi bàn giao cho đơn vị vận chuyển; trạng thái đơn được cập nhật trong mục Đơn hàng của tôi. Sản phẩm **Pre-order** giao theo tiến độ hàng về của từng đợt.

## Khi nhận hàng
Bạn nên quay video lúc mở hộp. Nếu sản phẩm lỗi do vận chuyển, liên hệ shop sớm để được hỗ trợ.
"""),
        Page(3, "chinh-sach-doi-tra", "Chính sách đổi trả", "Điều kiện và cách đổi trả sản phẩm.", now, """
## Điều kiện đổi trả
- Áp dụng trong **7 ngày** kể từ khi nhận hàng.
- Sản phẩm **lỗi sản xuất** hoặc **giao sai mẫu**.
- Cần giữ hóa đơn và tình trạng sản phẩm như lúc nhận (hộp, phụ kiện, tem).

## Cách yêu cầu đổi trả
Gửi yêu cầu qua trang **Liên hệ** hoặc khung hỗ trợ, ghi rõ mã đơn hàng và mô tả lỗi, kèm ảnh/video mở hộp nếu có. Shop phản hồi trong giờ làm việc.

## Hàng Pre-order và hàng 2nd
Sản phẩm pre-order được cập nhật tiến độ theo đợt hàng; shop thông báo khi cần thanh toán phần còn lại. Hàng 2nd (ký gửi) bán theo đúng tình trạng đã mô tả.
"""),
        Page(4, "chinh-sach-bao-mat", "Chính sách bảo mật thông tin", "Thông tin chúng tôi thu thập và cách bảo vệ thông tin của bạn.", now, """
## Thông tin chúng tôi thu thập
- Thông tin tài khoản: họ tên, email, số điện thoại, ngày sinh (nếu bạn cung cấp).
- Khi đăng nhập bằng Google hoặc Facebook: họ tên, email, ảnh đại diện và mã tài khoản do Google / Facebook cung cấp (ảnh đổi hoặc xóa được ở trang Tài khoản) — shop không nhận và không lưu mật khẩu Google / Facebook của bạn, không đăng bài hay đọc bạn bè trên Facebook của bạn. Muốn xóa tài khoản và dữ liệu này, bạn liên hệ shop qua trang Liên hệ hoặc email ở cuối trang.
- Thông tin giao hàng: tên người nhận, số điện thoại, địa chỉ.
- Nội dung bạn gửi: liên hệ hỗ trợ, đánh giá và bình luận sản phẩm, bài viết cộng đồng, yêu cầu ký gửi kèm ảnh.
- Câu hỏi cho trợ lý AI trong khung chat: được chuyển tới một dịch vụ AI bên ngoài để soạn câu trả lời, khung chat ghi rõ tên dịch vụ đang dùng. Nếu là Workers AI của Cloudflare: Cloudflare không giữ lại câu hỏi và không dùng để huấn luyện AI. Nếu là Gemini của Google (bản miễn phí): Google có thể lưu, cho nhân viên đọc và dùng câu hỏi để cải thiện sản phẩm của họ, nên chỉ dành cho người từ 18 tuổi. Shop che số điện thoại và email trước khi gửi, chỉ lưu số câu đã hỏi trong ngày, không lưu nội dung. Bạn đừng nhập tên, địa chỉ, mật khẩu hay số thẻ vào khung này.

## Mục đích sử dụng
Xử lý và giao đơn hàng, hỗ trợ khách hàng, gửi email đặt lại mật khẩu khi bạn yêu cầu, và gửi thông báo nếu bạn đăng ký nhận tin.

## Bảo vệ thông tin
- Mật khẩu được mã hóa một chiều, nhân viên không xem được.
- Chỉ nhân viên được phân quyền mới xem thông tin đơn hàng.
- Website dùng cookie để duy trì đăng nhập và giỏ hàng.

## Quyền của bạn
Bạn có thể xem và sửa thông tin cá nhân trong trang Tài khoản. Để yêu cầu xóa dữ liệu, liên hệ shop qua trang Liên hệ.
"""),
        Page(5, "dieu-khoan-dich-vu", "Điều khoản dịch vụ", "Quy định khi sử dụng website và mua hàng tại ichiE Shop.", now, """
## Tài khoản
Bạn chịu trách nhiệm bảo mật mật khẩu tài khoản của mình. Tài khoản vi phạm quy định có thể bị khóa.

## Đơn hàng và giá
- Giá và phí vận chuyển được hệ thống tính lại khi đặt hàng; số tiền trên trang thanh toán là số tiền cuối cùng.
- Đơn chỉ được xác nhận khi còn hàng. Nếu sản phẩm vừa hết, shop sẽ báo và bạn có thể đặt lại.
- Mã giảm giá áp dụng theo điều kiện của từng mã (thời hạn, giá trị đơn tối thiểu, số lượt dùng).

## Nội dung do người dùng gửi
Đánh giá, bài viết cộng đồng và tin ký gửi được kiểm duyệt trước khi hiển thị. Shop có quyền ẩn nội dung không phù hợp.

## Liên hệ
Zalo 0909 877 520 · Email bigbosss2k5@gmail.com · Hỗ trợ từ 8:30 đến 21:00 mỗi ngày.
""")
    };

    private static StaticPage Page(int position, string slug, string title, string summary, DateTime now, string content) => new()
    {
        Slug = slug, Title = title, Summary = summary, Content = content.Trim(),
        ShowInFooter = true, IsPublished = true, Position = position, CreatedAt = now, UpdatedBy = SampleAuthor
    };
}
