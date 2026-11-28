using Microsoft.AspNetCore.Identity;

namespace MYAcedemy_IdentitiyEmailProject.Entites
{
    public class AppUser : IdentityUser
    {
        public string? Name { get; set; }
        public string? Surname { get; set; }

        public string? Description { get; set; }

        public string? ImageUrl { get; set; }
        public int? ValidCode { get; set; }
    }
}
