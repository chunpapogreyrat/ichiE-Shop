# Ảnh sơ đồ xuất sẵn (dùng cho Word / PowerPoint)

Bốn ảnh dưới đây được xuất từ các sơ đồ Mermaid trong `../so-do.md`, nền trắng, chữ Times New Roman,
độ phân giải cao (gấp 2,5 lần) để in A4 không vỡ. Chúng đã được nhúng sẵn trong
`docs/de-cuong/De_Cuong_DATN_ichiE_Shop_Microservice.docx` (ở thư mục gốc dự án).

| Tệp | Nội dung | Nguồn |
|---|---|---|
| `h31-ranh-gioi-csdl.png` | Ranh giới 4 cơ sở dữ liệu và các sự kiện đồng bộ | `so-do.md` §6.1 |
| `h32-saga-dat-hang.png` | Luồng đặt hàng theo mẫu saga (bản rút gọn cho báo cáo) | viết riêng cho Word |
| `h33-trien-khai-docker.png` | Mô hình triển khai Docker với 3 bản Catalog | `so-do.md` §8.1 |
| `h34-truoc-sau.png` | Kiến trúc trước và sau khi tách | `so-do.md` §9 |

**Muốn xuất lại hoặc xuất thêm sơ đồ khác:** dán khối ```mermaid``` từ `so-do.md` vào <https://mermaid.live>
rồi chọn *Actions → PNG*. Lưu ý sơ đồ sequence đầy đủ ở §4 rất rộng, khi co vào khổ A4 chữ sẽ nhỏ —
bản rút gọn `h32` dành riêng cho báo cáo in.
