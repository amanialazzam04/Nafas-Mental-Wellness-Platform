using System.ComponentModel.DataAnnotations;

namespace Nafas.Models;

public sealed class AccountRegisterViewModel
{
    [Required(ErrorMessage = "Enter your full name. / أدخل اسمك الكامل.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters. / يجب أن يتراوح الاسم بين حرفين و100 حرف.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your email address. / أدخل بريدك الإلكتروني.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address. / أدخل بريدًا إلكترونيًا صحيحًا.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose an account type. / اختر نوع الحساب.")]
    public string AccountType { get; set; } = "user";

    [Required(ErrorMessage = "Create a password. / أنشئ كلمة مرور.")]
    [StringLength(128, MinimumLength = 12, ErrorMessage = "Use 12 to 128 characters. / استخدم من 12 إلى 128 حرفًا.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).{12,128}$", ErrorMessage = "Use uppercase and lowercase letters, a number, and a symbol. / استخدم أحرفًا كبيرة وصغيرة ورقمًا ورمزًا.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm your password. / أكّد كلمة المرور.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match. / كلمتا المرور غير متطابقتين.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool TermsAccepted { get; set; }
}
