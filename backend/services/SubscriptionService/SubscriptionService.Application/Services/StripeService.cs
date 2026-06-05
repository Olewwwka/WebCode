using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;
using Stripe.Checkout;
using SubscriptionService.Core.Enums;

namespace SubscriptionService.Application.Services;

public class StripeService : IStripeService
{
    private readonly ILogger<StripeService> _logger;
    private readonly Dictionary<SubscriptionTier, string> _priceIds;

    public StripeService(IConfiguration configuration, ILogger<StripeService> logger)
    {
        _logger = logger;
        
        var secretKey = configuration["Stripe:SecretKey"] 
            ?? throw new InvalidOperationException("Stripe:SecretKey not configured");
        
        StripeConfiguration.ApiKey = secretKey;
        
        
        _priceIds = new Dictionary<SubscriptionTier, string>
        {
            { SubscriptionTier.Silver, configuration["Stripe:Prices:Silver"] ?? "" },
            { SubscriptionTier.Gold, configuration["Stripe:Prices:Gold"] ?? "" }
        };
    }

    public async Task<string> CreateCustomerAsync(Guid userId, string email, CancellationToken cancellationToken = default)
    {
        var options = new CustomerCreateOptions
        {
            Email = email,
            Metadata = new Dictionary<string, string>
            {
                { "userId", userId.ToString() }
            }
        };

        var service = new CustomerService();
        var customer = await service.CreateAsync(options, cancellationToken: cancellationToken);
        
        _logger.LogInformation("Created Stripe customer {CustomerId} for user {UserId}", customer.Id, userId);
        
        return customer.Id;
    }

    public async Task<CreateCheckoutSessionResult> CreateCheckoutSessionAsync(
        string customerId, 
        SubscriptionTier tier, 
        string successUrl, 
        string cancelUrl, 
        CancellationToken cancellationToken = default)
    {
        if (!_priceIds.TryGetValue(tier, out var priceId) || string.IsNullOrEmpty(priceId))
        {
            throw new InvalidOperationException($"Price ID not configured for tier {tier}");
        }

        var options = new SessionCreateOptions
        {
            Customer = customerId,
            Mode = "subscription",
            LineItems = new List<SessionLineItemOptions>
            {
                new SessionLineItemOptions
                {
                    Price = priceId,
                    Quantity = 1
                }
            },
            SuccessUrl = successUrl + "?session_id={CHECKOUT_SESSION_ID}",
            CancelUrl = cancelUrl,
            Metadata = new Dictionary<string, string>
            {
                { "tier", tier.ToString() }
            }
        };

        var service = new SessionService();
        var session = await service.CreateAsync(options, cancellationToken: cancellationToken);
        
        _logger.LogInformation("Created checkout session {SessionId} for customer {CustomerId}, tier {Tier}", 
            session.Id, customerId, tier);

        return new CreateCheckoutSessionResult(session.Id, session.Url);
    }

    public async Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default)
    {
        var options = new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer = customerId,
            ReturnUrl = returnUrl
        };

        var service = new Stripe.BillingPortal.SessionService();
        var session = await service.CreateAsync(options, cancellationToken: cancellationToken);
        
        return session.Url;
    }

    public async Task CancelSubscriptionAsync(string subscriptionId, CancellationToken cancellationToken = default)
    {
        var service = new Stripe.SubscriptionService();
        await service.CancelAsync(subscriptionId, cancellationToken: cancellationToken);
        
        _logger.LogInformation("Canceled subscription {SubscriptionId}", subscriptionId);
    }

    public async Task<Stripe.Subscription?> GetLatestSubscriptionAsync(string customerId, CancellationToken cancellationToken = default)
    {
        var service = new Stripe.SubscriptionService();
        var subscriptions = await service.ListAsync(new SubscriptionListOptions
        {
            Customer = customerId,
            Limit = 10,
            Status = "all"
        }, cancellationToken: cancellationToken);

        return subscriptions.Data
            .OrderByDescending(s => s.Created)
            .FirstOrDefault();
    }
}
