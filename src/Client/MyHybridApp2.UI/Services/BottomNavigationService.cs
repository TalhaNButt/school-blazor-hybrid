using Microsoft.AspNetCore.Components.Authorization;
using MyHybridApp2.UI.Models;

namespace MyHybridApp2.UI.Services;

public sealed class BottomNavigationService(AuthenticationStateProvider authenticationStateProvider)
    : IBottomNavigationService
{
    private static readonly IReadOnlyList<BottomNavigationItem> _items =
    [
        new() { Id = "feed", Label = "Feed", Icon = "🏠", Route = "/home", SortOrder = 1 },
        new() { Id = "announcements", Label = "Announcements", Icon = "📣", Route = "/announcements", SortOrder = 2 },
        new() { Id = "calendar", Label = "Calendar", Icon = "🗓️", Route = "/calendar", SortOrder = 3 },
        new() { Id = "diary", Label = "Diary", Icon = "📔", Route = "/diary", SortOrder = 4 },
        new() { Id = "diary-view", Label = "Diary View", Icon = "👪", Route = "/diary-view", SortOrder = 5 }
    ];

    public async Task<IReadOnlyList<BottomNavigationItem>> GetItemsAsync()
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var items = _items.AsEnumerable();

        if (user.IsInRole("teacher"))
        {
            items = items.Where(item => item.Id != "diary-view");
        }
        else if (user.IsInRole("student") || user.IsInRole("parent"))
        {
            items = items.Where(item => item.Id != "diary");
        }

        return [.. items.OrderBy(item => item.SortOrder)];
    }
}
