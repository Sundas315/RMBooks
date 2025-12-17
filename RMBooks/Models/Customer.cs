using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RMBooks.Models
{
    public class Customer
    {
        [Key]
        public int customer_id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, MinimumLength = 5, ErrorMessage = "Name must be at least 5 characters")]
        public string customer_name { get; set; }

        [Required(ErrorMessage = "Phone is required")]
        [RegularExpression(@"^\d{11,15}$", ErrorMessage = "Phone must be 11–15 digits")]
        public string customer_phone { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid Email")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Email must contain @ and a valid domain")]
        public string customer_email { get; set; }
        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 4, ErrorMessage = "Password must be at least 4 characters")]
        public string customer_password { get; set; }
        [Required(ErrorMessage = "Gender is required")]
        public string customer_gander { get; set; }
        [Required(ErrorMessage = "Country is required")]
        public string customer_country { get; set; }
        [Required(ErrorMessage = "City is required")]
        public string customer_city { get; set; }
        [Required(ErrorMessage = "Address is required")]
        public string customer_address { get; set; }
        public string customer_image { get; set; }

        [NotMapped]
        public int role_id { get; set; } = 2;
    }
}
