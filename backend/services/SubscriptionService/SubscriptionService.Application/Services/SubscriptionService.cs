using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;
using SubscriptionService.Core.Entities;
using SubscriptionService.Core.Enums;
using SubscriptionService.Infrastructure.Repositories;

namespace SubscriptionService.Application.Services;

public class SubscriptionServiceImpl : ISubscriptionService
{
    private readonly ISubscriptionRepository _repository;
    private readonly IStripeService _stripeService;
    private readonly ILogger<SubscriptionServiceImpl> _logger;
    private readonly string _webhookSecret;

    public SubscriptionServiceImpl(
        ISubscriptionRepository repository,
        IStripeService stripeService,
        IConfiguration configuration,
        ILogger<SubscriptionServiceImpl> logger)
    {
        _repository = repository;
        _stripeService = stripeService;
        _logger = logger;
        _webhookSecret = configuration["Stripe:WebhookSecret"] ?? "";
    }

    public async Task<Core.Entities.Subscription?> GetUserSubscriptionAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var subscription = await _repository.GetByUserIdAsync(userId, cancellationToken);

        if (subscription?.StripeCustomerId != null)
        {
            subscription = await RefreshFromStripeIfNeededAsync(subscription, cancellationToken);
        }

        return subscription;
    }

    public async Task<SubscriptionTier> GetUserTierAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var subscription = await GetUserSubscriptionAsync(userId, cancellationToken);

        if (subscription == null || subscription.Status != SubscriptionStatus.Active)
        {
            return SubscriptionTier.Bronze;
        }

        if (subscription.EndDate.HasValue && 
            subscription.EndDate.Value > new DateTime(1971, 1, 1, 0, 0, 0, DateTimeKind.Utc) &&
            subscription.EndDate.Value < DateTime.UtcNow)
        {
            return SubscriptionTier.Bronze;
        }

        return subscription.Tier;
    }

    public async Task<bool> HasTierAccessAsync(Guid userId, SubscriptionTier requiredTier, CancellationToken cancellationToken = default)
    {
        var userTier = await GetUserTierAsync(userId, cancellationToken);
        return userTier >= requiredTier;
    }

    public async Task<CreateCheckoutSessionResult> CreateCheckoutSessionAsync(
        Guid userId, 
        string email, 
        SubscriptionTier tier, 
        string successUrl, 
        string cancelUrl, 
        CancellationToken cancellationToken = default)
    {
        var subscription = await _repository.GetByUserIdAsync(userId, cancellationToken);
        string customerId;

        if (subscription?.StripeCustomerId != null)
        {
            customerId = subscription.StripeCustomerId;
        }
        else
        {
            customerId = await _stripeService.CreateCustomerAsync(userId, email, cancellationToken);

            var newSubscription = new Core.Entities.Subscription
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Tier = SubscriptionTier.Bronze,
                Status = SubscriptionStatus.Active,
                StripeCustomerId = customerId,
                StartDate = DateTime.UtcNow
            };
            await _repository.CreateAsync(newSubscription, cancellationToken);
        }

        return await _stripeService.CreateCheckoutSessionAsync(customerId, tier, successUrl, cancelUrl, cancellationToken);
    }

    public async Task<string> CreatePortalSessionAsync(Guid userId, string returnUrl, CancellationToken cancellationToken = default)
    {
        var subscription = await _repository.GetByUserIdAsync(userId, cancellationToken);

        if (subscription?.StripeCustomerId == null)
        {
            throw new InvalidOperationException("User has no Stripe customer");
        }

        return await _stripeService.CreatePortalSessionAsync(subscription.StripeCustomerId, returnUrl, cancellationToken);
    }

    private async Task<Core.Entities.Subscription> RefreshFromStripeIfNeededAsync(
        Core.Entities.Subscription subscription,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(subscription.StripeSubscriptionId) &&
            subscription.Status == SubscriptionStatus.Active &&
            subscription.Tier != SubscriptionTier.Bronze)
        {
            return subscription;
        }

        var stripeSubscription = await _stripeService.GetLatestSubscriptionAsync(
            subscription.StripeCustomerId!,
            cancellationToken);

        if (stripeSubscription == null)
        {
            return subscription;
        }

        subscription.StripeSubscriptionId = stripeSubscription.Id;
        subscription.Status = stripeSubscription.Status switch
        {
            "active" => SubscriptionStatus.Active,
            "trialing" => SubscriptionStatus.Active,
            "past_due" => SubscriptionStatus.PastDue,
            "canceled" => SubscriptionStatus.Canceled,
            "unpaid" => SubscriptionStatus.PastDue,
            _ => subscription.Status
        };

        subscription.Tier = MapTierFromStripePrice(stripeSubscription) ?? subscription.Tier;

        if (stripeSubscription.CurrentPeriodStart != default)
        {
            subscription.StartDate = stripeSubscription.CurrentPeriodStart;
        }

        if (stripeSubscription.CurrentPeriodEnd != default)
        {
            subscription.EndDate = stripeSubscription.CurrentPeriodEnd;
        }

        await _repository.UpdateAsync(subscription, cancellationToken);

        return subscription;
    }

    private static SubscriptionTier? MapTierFromStripePrice(Stripe.Subscription stripeSubscription)
    {
        var priceId = stripeSubscription.Items?.Data?.FirstOrDefault()?.Price?.Id;
        var nickname = stripeSubscription.Items?.Data?.FirstOrDefault()?.Price?.Nickname;

        var source = $"{priceId} {nickname}".ToLowerInvariant();

        if (source.Contains("gold"))
        {
            return SubscriptionTier.Gold;
        }

        if (source.Contains("silver"))
        {
            return SubscriptionTier.Silver;
        }

        return null;
    }

    public async Task HandleWebhookAsync(string json, string signature, CancellationToken cancellationToken = default)
    {
        Event stripeEvent;

        try
        {
            stripeEvent = EventUtility.ConstructEvent(json, signature, _webhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe webhook signature verification failed");
            throw;
        }

        _logger.LogInformation("Processing Stripe webhook: {EventType}", stripeEvent.Type);

        switch (stripeEvent.Type)
        {
            case "checkout.session.completed":
                await HandleCheckoutSessionCompletedAsync(stripeEvent, cancellationToken);
                break;

            case "customer.subscription.updated":
                await HandleSubscriptionUpdatedAsync(stripeEvent, cancellationToken);
                break;

            case "customer.subscription.deleted":
                await HandleSubscriptionDeletedAsync(stripeEvent, cancellationToken);
                break;

            case "invoice.payment_failed":
                await HandlePaymentFailedAsync(stripeEvent, cancellationToken);
                break;
        }
    }

    private async Task HandleCheckoutSessionCompletedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var session = stripeEvent.Data.Object as Stripe.Checkout.Session;
        if (session == null) return;

        var subscription = await _repository.GetByStripeCustomerIdAsync(session.CustomerId, cancellationToken);
        if (subscription == null)
        {
            _logger.LogWarning("No subscription found for customer {CustomerId}", session.CustomerId);
            return;
        }

        if (session.Metadata.TryGetValue("tier", out var tierStr) && 
            Enum.TryParse<SubscriptionTier>(tierStr, out var tier))
        {
            subscription.Tier = tier;
            subscription.Status = SubscriptionStatus.Active;
            subscription.StripeSubscriptionId = session.SubscriptionId;
            subscription.StartDate = DateTime.UtcNow;
            subscription.EndDate = DateTime.UtcNow.AddMonths(1);

            await _repository.UpdateAsync(subscription, cancellationToken);

            _logger.LogInformation("Subscription activated for user {UserId}, tier {Tier}", 
                subscription.UserId, tier);
        }
    }

    private async Task HandleSubscriptionUpdatedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var stripeSubscription = stripeEvent.Data.Object as Stripe.Subscription;
        if (stripeSubscription == null) return;

        var subscription = await _repository.GetByStripeSubscriptionIdAsync(stripeSubscription.Id, cancellationToken);
        if (subscription == null) return;

        subscription.Status = stripeSubscription.Status switch
        {
            "active" => SubscriptionStatus.Active,
            "past_due" => SubscriptionStatus.PastDue,
            "canceled" => SubscriptionStatus.Canceled,
            _ => subscription.Status
        };

        if (stripeSubscription.CurrentPeriodEnd != default)
        {
            subscription.EndDate = stripeSubscription.CurrentPeriodEnd;
        }

        await _repository.UpdateAsync(subscription, cancellationToken);
    }

    private async Task HandleSubscriptionDeletedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var stripeSubscription = stripeEvent.Data.Object as Stripe.Subscription;
        if (stripeSubscription == null) return;

        var subscription = await _repository.GetByStripeSubscriptionIdAsync(stripeSubscription.Id, cancellationToken);
        if (subscription == null) return;

        subscription.Status = SubscriptionStatus.Canceled;
        subscription.Tier = SubscriptionTier.Bronze;
        subscription.CanceledAt = DateTime.UtcNow;

        await _repository.UpdateAsync(subscription, cancellationToken);

        _logger.LogInformation("Subscription canceled for user {UserId}", subscription.UserId);
    }

    private async Task HandlePaymentFailedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var invoice = stripeEvent.Data.Object as Invoice;
        if (invoice == null) return;

        var subscription = await _repository.GetByStripeCustomerIdAsync(invoice.CustomerId, cancellationToken);
        if (subscription == null) return;

        subscription.Status = SubscriptionStatus.PastDue;
        await _repository.UpdateAsync(subscription, cancellationToken);

        _logger.LogWarning("Payment failed for user {UserId}", subscription.UserId);
    }
}
