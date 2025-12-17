using System.ComponentModel.DataAnnotations;

namespace RMBooks.Models
{
    public class Category
    {
        [Key]
        public int category_id { get; set; }
        [Required]
        public string category_name { get; set; }
    }
}
