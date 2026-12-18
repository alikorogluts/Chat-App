using chatApi.Controllers;
using chatApi.Data;
using chatApi.Dto.MessageDtos;
using chatApi.Entity;
using chatApi.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var options = new DbContextOptionsBuilder<ChatDbContext>().UseInMemoryDatabase("messages").Options;
using var db = new ChatDbContext(options);
db.Messages.Add(new Message { MessageId = 1, SenderId = 10, ReceiverId = 20, Text = "original" });
await db.SaveChangesAsync();
// Rejection must happen before any email or SignalR dependency is used.
var controller = new MessageController(db, null!, null!) {
    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
};
foreach (var id in new[] { "20", "30" })
{
    controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, id)], "test"));
    if (await controller.DeleteMessage(1) is not NotFoundObjectResult ||
        await controller.UpdateMessage(new UpdateMessageDto { MessageId = 1, Text = "changed" }) is not NotFoundObjectResult)
        throw new Exception("Only the sender may modify a message");
}
if (db.Messages.Single().Text != "original" || db.ChangeTracker.HasChanges())
    throw new Exception("Rejected request changed data");
if (!Attribute.IsDefined(typeof(ChatHub), typeof(AuthorizeAttribute)))
    throw new Exception("Hub must require authentication");
if (await controller.Download("..", "config.json") is not NotFoundResult)
    throw new Exception("Unexpected attachment path");
static FormFile FileOf(string name, byte[] bytes) => new(new MemoryStream(bytes), 0, bytes.Length, "file", name);
if (await chatApi.Service.AttachmentValidation.IsAllowedAsync(FileOf("fake.png", "<html>"u8.ToArray()), true))
    throw new Exception("Disguised upload accepted");
if (!await chatApi.Service.AttachmentValidation.IsAllowedAsync(FileOf("valid.png", new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }), true))
    throw new Exception("PNG signature rejected");
if (await chatApi.Service.AttachmentValidation.IsAllowedAsync(FileOf("fake.pdf", "%PDF-1.7"u8.ToArray()), false))
    throw new Exception("PDF not allowed in support images");
if (await chatApi.Service.AttachmentValidation.IsAllowedAsync(FileOf("empty.png", []), true))
    throw new Exception("Empty attachment accepted");
Console.WriteLine("Message ownership, hub authorization, attachment paths and file signatures passed.");
