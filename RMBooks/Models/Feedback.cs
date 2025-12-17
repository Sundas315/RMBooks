using System.ComponentModel.DataAnnotations;

namespace RMBooks.Models
{
    public class Feedback
    {
        [Key]
        public int feedback_id { get; set; }
        public string user_name { get; set; }
        public string user_massage { get; set; }

    }
}