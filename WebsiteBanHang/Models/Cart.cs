using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace WebsiteBanHang.Models
{
    public class Cart
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }
        
        [ValidateNever]
        public ApplicationUser User { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [ValidateNever]
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    }
}
