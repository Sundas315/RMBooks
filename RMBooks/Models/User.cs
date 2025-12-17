namespace RMBooks.Models
{
    public class User
    {
        public int user_id { get; set; }
        public string user_name { get; set; }
        public string user_email { get; set; }
        public string user_password { get; set; }
        public string user_phone { get; set; }
        public string user_address { get; set; }
        public string user_gender { get; set; }
        public string user_city { get; set; }
        public DateTime created_at { get; set; } = DateTime.Now;
    }

}
