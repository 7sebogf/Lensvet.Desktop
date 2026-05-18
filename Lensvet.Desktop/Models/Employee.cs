namespace Lensvet.Desktop.Models
{
    public class Employee
    {
        public int Id { get; set; }
        public string LastName { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string Position { get; set; } = "";
        public string PhoneNumber { get; set; } = "";
        public bool IsAvailable { get; set; }
        public string FullName => $"{LastName} {FirstName}";
    }
}