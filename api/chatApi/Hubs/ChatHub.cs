using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace chatApi.Hubs;

// Only validated controller actions publish events. SignalR manages all tabs for a user.
[Authorize]
public sealed class ChatHub : Hub { }
