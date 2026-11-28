using System.ComponentModel.DataAnnotations;

namespace MYAcedemy_IdentitiyEmailProject.Models
{
    public class UserLoginViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adınızı girin.")]
        public string? UserName { get; set; }

        [Required(ErrorMessage = "Şifrenizi girin.")]
        public string? Password { get; set; }

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
