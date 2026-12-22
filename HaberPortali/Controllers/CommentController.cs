using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HaberPortali.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CommentController : Controller
    {
        private readonly CommentRepository _commentRepository;

        public CommentController(CommentRepository commentRepository)
        {
            _commentRepository = commentRepository;
        }

        public async Task<IActionResult> Index(string? status)
        {
            var comments = await _commentRepository.GetAllWithDetailsAsync();

            if (status == "approved")
                comments = comments.Where(c => c.IsApproved).ToList();
            else if (status == "pending")
                comments = comments.Where(c => !c.IsApproved).ToList();

            ViewBag.SelectedStatus = status;
            return View(comments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleApproval(int id)
        {
            var comment = await _commentRepository.GetByIdAsync(id);
            if (comment == null)
                return Json(new { success = false, message = "Yorum bulunamadı." });

            comment.IsApproved = !comment.IsApproved;
            _commentRepository.Update(comment);
            await _commentRepository.SaveChangesAsync();

            return Json(new { success = true, isApproved = comment.IsApproved });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var comment = await _commentRepository.GetByIdAsync(id);
            if (comment == null)
                return NotFound();

            _commentRepository.Delete(comment);
            await _commentRepository.SaveChangesAsync();

            TempData["Success"] = "Yorum silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}