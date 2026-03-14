using System.Security.Claims;
using AutoMapper;
using ChatService.BLL.Models;
using ChatService.BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatsController : ControllerBase
{
    private readonly IChatApplicationService _chatService;
    private readonly IMapper _mapper;

    public ChatsController(IChatApplicationService chatService, IMapper mapper)
    {
        _chatService = chatService;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ChatSummaryDto>>> GetChats(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var chats = await _chatService.GetUserChatsAsync(userId, cancellationToken);
        return Ok(chats.Select(_mapper.Map<ChatSummaryDto>));
    }

    [HttpGet("{chatId:guid}/messages")]
    public async Task<ActionResult<IEnumerable<MessageDto>>> GetMessages(Guid chatId, [FromQuery] int take = 50, [FromQuery] DateTime? before = null, CancellationToken cancellationToken = default)
    {
        var messages = await _chatService.GetMessagesAsync(chatId, take, before, cancellationToken);
        return Ok(messages.Select(_mapper.Map<MessageDto>));
    }

    [HttpPost("project/{projectId:guid}")]
    public async Task<ActionResult<ChatSummaryDto>> EnsureProjectChat(Guid projectId, [FromBody] IEnumerable<Guid> participantIds, CancellationToken cancellationToken)
    {
        var conversation = await _chatService.EnsureProjectChatAsync(projectId, participantIds, cancellationToken);
        return Ok(_mapper.Map<ChatSummaryDto>(conversation));
    }

    [HttpPost("direct")]
    public async Task<ActionResult<ChatSummaryDto>> CreateDirectChat([FromBody] DirectChatRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var conversation = await _chatService.EnsureDirectChatAsync(userId, request.TargetUserId, cancellationToken);
        return Ok(_mapper.Map<ChatSummaryDto>(conversation));
    }

    [HttpPost("{chatId:guid}/messages")]
    public async Task<ActionResult<MessageDto>> SendMessage(Guid chatId, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var message = await _chatService.SendMessageAsync(chatId, userId, request.Content, cancellationToken);
        return Ok(_mapper.Map<MessageDto>(message));
    }

    [HttpPost("{chatId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid chatId, [FromBody] DateTime readAt, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        await _chatService.MarkReadAsync(chatId, userId, readAt, cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
