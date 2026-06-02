using System.ComponentModel.DataAnnotations;

namespace _1782_huynhngocphuong.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; } = "";

        [Required, EmailAddress]
        public string Email { get; set; } = "";

        [Required, StringLength(100)]
        public string Password { get; set; } = "";

        public string Role { get; set; } = "User"; // Admin, User

        [Required]
        public DateTime DateOfBirth { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(15)]
        public string? PhoneNumber { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ===== Các field bổ sung =====
        public bool IsLocked { get; set; } = false;
        public int FailedLoginAttempts { get; set; } = 0;
        public DateTime? LockoutEnd { get; set; }

        [StringLength(500)]
        public string? AvatarUrl { get; set; } // Avatar chính

        // Navigation: nhiều avatar (chỉ Admin được thêm)
        public List<UserAvatar>? Avatars { get; set; }
    }
}
