using System.ComponentModel.DataAnnotations;

namespace ±d¥ÐÃ±¨ì¨t²Î.Models
{
    public class Attendance
    {
        public int Id { get; set; }

        [Required]
        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;

        public DateTime Timestamp { get; set; }

        // true = check-in, false = check-out
        public bool IsCheckIn { get; set; }
    }
}
