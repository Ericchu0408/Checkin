using Microsoft.AspNetCore.Mvc;
using 康田簽到系統.Models;
using Microsoft.EntityFrameworkCore;
using 康田簽到系統.Services;

namespace 康田簽到系統.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ILineNotifier _notifier;

        public AttendanceController(AppDbContext db, ILineNotifier notifier)
        {
            _db = db;
            _notifier = notifier;
        }

        // 簽到主頁面
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var students = await _db.Students.ToListAsync();
            return View(students);
        }

        // 接收刷卡請求（來自讀卡機或模擬按鈕）
        [HttpPost]
        public async Task<IActionResult> Swipe([FromForm] string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return BadRequest("請提供卡號");

            var student = await _db.Students.FirstOrDefaultAsync(s => s.CardId == cardId);
            if (student == null) return NotFound("找不到此卡號的學生");

            // 根據上一筆紀錄決定是簽到還是簽出
            var last = await _db.Attendances
                .Where(a => a.StudentId == student.Id)
                .OrderByDescending(a => a.Timestamp)
                .FirstOrDefaultAsync();

            bool isCheckIn = last == null || !last.IsCheckIn;

            var now = DateTime.Now; // 伺服器在台灣，直接使用本地時間
            _db.Attendances.Add(new Attendance
            {
                StudentId = student.Id,
                Timestamp = now,
                IsCheckIn = isCheckIn
            });
            await _db.SaveChangesAsync();

            // 通知家長
            var action = isCheckIn ? "到達補習班" : "離開補習班";
            var timeStr = now.ToString("HH:mm");
            var msg = $"您好，{student.Name} 已於 {timeStr} {action}。";

            if (!string.IsNullOrEmpty(student.ParentLineUserId))
            {
                try { await _notifier.NotifyAsync(student.ParentLineUserId, msg); }
                catch { /* 通知失敗不影響簽到紀錄 */ }
            }

            return Ok(new { student = student.Name, action, time = timeStr });
        }
    }
}
