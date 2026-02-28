using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace 康田簽到系統.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required]
        public string CardId { get; set; } = string.Empty;

        [Required]
        public string Name { get; set; } = string.Empty;

        // 家長的 LINE User ID（格式：U + 32 位英數字，例如 U1a2b3c4d5e6f...）
        // 家長加入 LINE Bot 好友後傳訊息，機器人會自動回覆其 User ID
        [Column("ParentLineToken")] // 保持資料庫欄位名稱不變
        public string? ParentLineUserId { get; set; }
    }
}
