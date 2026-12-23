
using Microsoft.AspNetCore.SignalR;

namespace Notification.Service;

public class NotificationHub : Hub
{
    public async Task JoinCourse(int courseSectionId)
    {
        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"course-{courseSectionId}");
    }

    public async Task LeaveCourse(int courseSectionId)
    {
        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            $"course-{courseSectionId}");
    }
}
