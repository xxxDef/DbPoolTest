using System;

namespace DbPoolTest.Models
{
    public class Record
    {
        public int Id { get; set; }
        public string Data { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
