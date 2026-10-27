using System.Reflection;
using IchiEShop.Identity.Application.Services;
using Microsoft.AspNetCore.Identity;

namespace IchiEShop.Identity.Test.Services;

public class VietnameseIdentityErrorDescriberTests
{
    private static IEnumerable<MethodInfo> ErrorMethods() =>
        typeof(IdentityErrorDescriber).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.ReturnType == typeof(IdentityError));

    private static object?[] DummyArgs(MethodInfo m) =>
        m.GetParameters().Select(p => p.ParameterType == typeof(int) ? (object?)6 : "abc").ToArray();

    [Fact]
    public void OverridesEveryErrorOfTheBaseDescriber_KeepingItsCode()
    {
        var baseDescriber = new IdentityErrorDescriber();
        var vi = new VietnameseIdentityErrorDescriber();
        var methods = ErrorMethods().ToList();
        Assert.NotEmpty(methods);

        foreach (var method in methods)
        {
            var original = (IdentityError)method.Invoke(baseDescriber, DummyArgs(method))!;
            var translated = (IdentityError)method.Invoke(vi, DummyArgs(method))!;

            // Code phải giữ nguyên (mã nguồn so khớp theo Code) còn mô tả phải được dịch — nếu bản Identity mới thêm một lỗi
            // mà chưa được override thì bài test này báo ngay.
            Assert.Equal(original.Code, translated.Code);
            Assert.NotEqual(original.Description, translated.Description);
            Assert.False(string.IsNullOrWhiteSpace(translated.Description), method.Name);
        }
    }

    [Fact]
    public void PasswordErrors_MentionTheActualRequirement()
    {
        var vi = new VietnameseIdentityErrorDescriber();

        Assert.Contains("6 ký tự", vi.PasswordTooShort(6).Description);
        Assert.Contains("chữ hoa", vi.PasswordRequiresUpper().Description);
        Assert.Contains("chữ số", vi.PasswordRequiresDigit().Description);
        Assert.Contains("ký tự đặc biệt", vi.PasswordRequiresNonAlphanumeric().Description);
    }
}
