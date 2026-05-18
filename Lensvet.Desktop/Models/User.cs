using System;

namespace Lensvet.Desktop.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
        public string FullName { get; set; } = "";
        public int? EmployeeId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastLoginAt { get; set; }
        public string Password { get; set; } = "";
    }
}