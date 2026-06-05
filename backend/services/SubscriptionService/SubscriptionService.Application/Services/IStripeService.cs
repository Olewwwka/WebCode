using SubscriptionService.Core.Enums;

namespace SubscriptionService.Application.Services;

public interface IStripeService
{
    Task<string> CreateCustomerAsync(Guid userId, string email, CancellationToken cancellationToken = default);
    Task<CreateCheckoutSessionResult> CreateCheckoutSessionAsync(string customerId, SubscriptionTier tier, string successUrl, string cancelUrl, CancellationToken cancellationToken = default);
    Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default);
    Task CancelSubscriptionAsync(string subscriptionId, CancellationToken cancellationToken = default);
    Task<Stripe.Subscription?> GetLatestSubscriptionAsync(string customerId, CancellationToken cancellationToken = default);
}

public record CreateCheckoutSessionResult(string SessionId, string Url);
