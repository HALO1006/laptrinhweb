namespace _1782_huynhngocphuong.Models
{
    public class UserAvatar
    {
        public int Id { get; set; }
        public string Url { get; set; } = "";
        public int UserId { get; set; }
        public User? User { get; set; }
    }
}
