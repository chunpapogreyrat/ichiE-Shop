using Microsoft.AspNetCore.Identity;

namespace IchiEShop.Identity.Domain;

/// <summary>Tài khoản người dùng — chỉ Identity service lưu và sửa (CSDL <c>IchiE_Identity</c>).</summary>
public class AppUser : IdentityUser
{
    public string? FullName { get; set; }
    /// <summary>URL ảnh đại diện. <c>null</c> = chưa từng có; chuỗi rỗng = khách đã xóa (xem <c>AvatarService</c>).</summary>
    public string? Avatar { get; set; }
    public bool? Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string Status { get; set; } = AccountStatuses.Active;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Lúc <see cref="IdentityUser.SecurityStamp"/> đổi lần cuối (UTC) — do <c>AppUserStore</c> tự ghi mỗi khi Identity đổi
    /// dấu (đổi/đặt lại mật khẩu, đổi vai trò, khóa). Gửi kèm sự kiện để service khác phân biệt token cũ bị thu hồi.
    /// </summary>
    public DateTime SecurityStampChangedAt { get; set; }
}

public static class AccountRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Warehouse = "Warehouse";
    public const string Customer = "Customer";

    /// <summary>Mọi vai trò được tạo sẵn.</summary>
    public static readonly string[] All = { Admin, Staff, Warehouse, Customer };

    /// <summary>Vai trò admin được gán qua màn Tài khoản.</summary>
    public static readonly string[] Assignable = { Admin, Staff, Customer };
}

public static class AccountStatuses
{
    public const string Active = "Active";
    public const string Locked = "Locked";
    public static readonly string[] All = { Active, Locked };
}
