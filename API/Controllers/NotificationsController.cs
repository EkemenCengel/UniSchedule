using API.DTOs;
using API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _service;
        private readonly ICurrentUserContext _currentUser;

        public NotificationsController(INotificationService service, ICurrentUserContext currentUser)
        {
            _service = service;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<NotificationDto>>> GetMine()
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var items = await _service.GetForUserAsync(userId);
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("unread")]
        public async Task<ActionResult<IEnumerable<NotificationDto>>> GetUnread()
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var items = await _service.GetUnreadForUserAsync(userId);
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpPost("{id:int}/read")]
        public async Task<ActionResult> MarkRead(int id)
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            await _service.MarkReadAsync(id, userId);
            return NoContent();
        }

        [HttpPost("read-all")]
        public async Task<ActionResult> MarkAllRead()
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            await _service.MarkAllReadAsync(userId);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id)
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            await _service.DeleteAsync(id, userId);
            return NoContent();
        }
    }
}
