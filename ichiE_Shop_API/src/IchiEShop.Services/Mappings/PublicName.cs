using IchiEShop.UserDirectory;

namespace IchiEShop.Services.Mappings;

/// <summary>Tên hiện công khai cạnh đánh giá / bình luận. Tài khoản chưa đặt họ tên có thể dùng email làm tên đăng nhập → che lại.</summary>
public static class PublicName
{
    public static string Of(UserAccount user)
    {
        if (!string.IsNullOrWhiteSpace(user.FullName)) return user.FullName.Trim();
        var at = user.UserName.IndexOf('@');
        return at < 0 ? user.UserName : user.UserName[..Math.Min(at, 3)] + "***";
    }
}
