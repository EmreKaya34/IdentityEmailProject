using System.ComponentModel.DataAnnotations;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Models
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "E-posta adresinizi girin.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        public string? Email { get; set; }
    }

    public class ResetPasswordViewModel
    {
        [Required]
        public string? UserId { get; set; }

        [Required]
        public string? Token { get; set; }

        [Required(ErrorMessage = "Yeni şifrenizi girin.")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Yeni şifrenizi tekrar girin.")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string? PasswordConfirm { get; set; }
    }

    public class ProfileInfoViewModel
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Ad 2-50 karakter olmalıdır.")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyad 2-50 karakter olmalıdır.")]
        public string? Surname { get; set; }

        [StringLength(300, ErrorMessage = "Hakkımda en fazla 300 karakter olabilir.")]
        public string? Description { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Mevcut şifrenizi girin.")]
        public string? CurrentPassword { get; set; }

        [Required(ErrorMessage = "Yeni şifrenizi girin.")]
        public string? NewPassword { get; set; }

        [Required(ErrorMessage = "Yeni şifrenizi tekrar girin.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string? ConfirmPassword { get; set; }
    }

    public class ProfilePageViewModel
    {
        public AppUser User { get; set; } = null!;
        public ProfileInfoViewModel Info { get; set; } = new();
        public ChangePasswordViewModel Password { get; set; } = new();
        public FolderCounts Counts { get; set; } = new();
        public string ActiveForm { get; set; } = "";   // hata hangi formdaysa onu vurgulamak için
    }

    public class DashboardViewModel
    {
        public AppUser User { get; set; } = null!;
        public FolderCounts Counts { get; set; } = new();
        public int ReceivedTotal { get; set; }
        public int TodayReceived { get; set; }
        public int WeekSent { get; set; }
        public int StarredUnread { get; set; }

        public List<MessageRowViewModel> Recent { get; set; } = new();
        public List<CategoryStat> CategoryStats { get; set; } = new();
        public List<ContactStat> TopContacts { get; set; } = new();

        // Son 30 günün günlük gelen / gönderilen sayıları (grafik)
        public List<string> TrafficLabels { get; set; } = new();
        public List<int> TrafficReceived { get; set; } = new();
        public List<int> TrafficSent { get; set; } = new();
    }

    public class CategoryStat
    {
        public int? CategoryId { get; set; }
        public string Name { get; set; } = "";
        public int Count { get; set; }
        public string Color { get; set; } = "";
    }

    public class ContactStat
    {
        public string Email { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Image { get; set; }
        public int Count { get; set; }
    }

    public class SidebarViewModel
    {
        public FolderCounts Counts { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public string ActiveMenu { get; set; } = "";
        public int? ActiveCategoryId { get; set; }
    }

    public class NavbarViewModel
    {
        public string FullName { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? ImageUrl { get; set; }
        public int Unread { get; set; }
        public List<MessageRowViewModel> LatestUnread { get; set; } = new();
        public string? Query { get; set; }
    }

    // _Avatar partial'ı için
    public record AvatarModel(string Name, string? Key, string? ImageUrl, string Size = "");
}
