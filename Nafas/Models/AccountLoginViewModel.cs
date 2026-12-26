using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class AccountLoginViewModel
{
    [Required(ErrorMessage = "Enter your email address. / أدخل بريدك الإلكتروني.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address. / أدخل بريدًا إلكترونيًا صحيحًا.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your password. / أدخل كلمة المرور.")]
    [StringLength(128, MinimumLength = 1)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}
