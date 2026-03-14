using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubscriptionService.Application.Services;
using SubscriptionService.Core.Enums;
using System.Security.Claims;

namespace SubscriptionService.API.Controllers;

[ApiController]
[Route("api/subscriptions")]
public class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;

    public SubscriptionController(ISubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMySubscription(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        var subscription = await _subscriptionService.GetUserSubscriptionAsync(userId.Value, cancellationToken);
        var tier = await _subscriptionService.GetUserTierAsync(userId.Value, cancellationToken);

        return Ok(new
        {
            tier = tier.ToString(),
            tierLevel = (int)tier,
            subscription = subscription == null ? null : new
            {
                id = subscription.Id,
                tier = subscription.Tier.ToString(),
                status = subscription.Status.ToString(),
                startDate = subscription.StartDate,
                endDate = subscription.EndDate
            }
        });
    }

    [HttpGet("users/{userId}/tier")]
    public async Task<IActionResult> GetUserTier(Guid userId, CancellationToken cancellationToken)
    {
        var tier = await _subscriptionService.GetUserTierAsync(userId, cancellationToken);
        
        return Ok(new
        {
            userId,
            tier = tier.ToString(),
            tierLevel = (int)tier
        });
    }

    [HttpGet("users/{userId}/access/{tier}")]
    public async Task<IActionResult> CheckTierAccess(Guid userId, SubscriptionTier tier, CancellationToken cancellationToken)
    {
        var hasAccess = await _subscriptionService.HasTierAccessAsync(userId, tier, cancellationToken);
        
        return Ok(new { hasAccess });
    }

    [HttpPost("checkout")]
    [Authorize]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        var email = GetUserEmail();
        
        if (userId == null || email == null) return Unauthorized();

        if (request.Tier == SubscriptionTier.Bronze)
        {
            return BadRequest("Cannot subscribe to Bronze tier");
        }

        var result = await _subscriptionService.CreateCheckoutSessionAsync(
            userId.Value, 
            email, 
            request.Tier, 
            request.SuccessUrl, 
            request.CancelUrl, 
            cancellationToken);

        return Ok(new { sessionId = result.SessionId, url = result.Url });
    }
    [HttpPost("portal")]
    [Authorize]
    public async Task<IActionResult> CreatePortalSession([FromBody] CreatePortalRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null) return Unauthorized();

        try
        {
            var url = await _subscriptionService.CreatePortalSessionAsync(userId.Value, request.ReturnUrl, cancellationToken);
            return Ok(new { url });
        }
        catch (InvalidOperationException)
        {
            return BadRequest("No active subscription found");
        }
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> HandleWebhook(CancellationToken cancellationToken)
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["Stripe-Signature"].FirstOrDefault();

        if (string.IsNullOrEmpty(signature))
        {
            return BadRequest("Missing Stripe-Signature header");
        }

        try
        {
            await _subscriptionService.HandleWebhookAsync(json, signature, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private Guid? GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    private string? GetUserEmail()
    {
        return User.FindFirst(ClaimTypes.Email)?.Value;
    }
}

public record CreateCheckoutRequest(SubscriptionTier Tier, string SuccessUrl, string CancelUrl);
public record CreatePortalRequest(string ReturnUrl);
