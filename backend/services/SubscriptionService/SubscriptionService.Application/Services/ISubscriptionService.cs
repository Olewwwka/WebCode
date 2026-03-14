using SubscriptionService.Core.Entities;
using SubscriptionService.Core.Enums;

namespace SubscriptionService.Application.Services;

public interface ISubscriptionService
{
    Task<Core.Entities.Subscription?> GetUserSubscriptionAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<SubscriptionTier> GetUserTierAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasTierAccessAsync(Guid userId, SubscriptionTier requiredTier, CancellationToken cancellationToken = default);
    Task<CreateCheckoutSessionResult> CreateCheckoutSessionAsync(Guid userId, string email, SubscriptionTier tier, string successUrl, string cancelUrl, CancellationToken cancellationToken = default);
    Task<string> CreatePortalSessionAsync(Guid userId, string returnUrl, CancellationToken cancellationToken = default);
    Task HandleWebhookAsync(string json, string signature, CancellationToken cancellationToken = default);
}
