using System;

namespace Lensvet.Desktop.Models
{
    public class RepairRequest
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = "";  // Добавь это поле
        public string Address { get; set; } = "";
        public string Description { get; set; } = "";
        public int PriorityLevel { get; set; }
        public string StatusName { get; set; } = "";
        public string AssignedEmployeeName { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public int StatusId { get; set; }
        public int? AssignedToEmployeeId { get; set; }
        public string? WorkerReport { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int? Rating { get; set; }

        public string PriorityText
        {
            get
            {
                if (PriorityLevel == 1) return "Аварийный";
                if (PriorityLevel == 2) return "Высокий";
                if (PriorityLevel == 3) return "Обычный";
                return "Низкий";
            }
        }
    }
}