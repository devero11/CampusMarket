using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Identity; 


namespace CampusMarket.Models
{
    public class UserProfile
    {
        public int Id { get; set; }

        public string? UserId { get; set; }



        [Required(ErrorMessage = "Numele afisat este obligatoriu . ")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Faculty { get; set; }

        [Phone(ErrorMessage = "Numar de telefon invalid. ")]
        public string? ContactPhone { get; set; }

        [StringLength(500)]
        public string? Bio { get; set; }

        public string? Image { get; set; }

        public virtual IdentityUser? User { get; set; }

    }
}
