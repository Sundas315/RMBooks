using System.ComponentModel.DataAnnotations;

namespace RMBooks.Models
{
    public class Book
    {
        [Key]
        public int book_id { get; set; }
        [Required]
        public string book_name { get; set; }
        [Required]
        public string book_price { get; set; }
        [Required]
        public string book_description { get; set; }
        public string book_image { get; set; }

        [Required]
        public int cat_id { get; set; }

    }
}
