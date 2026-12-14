using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using Statera.Infrastructure;

namespace Statera.Api.Endpoints;

public class StripeOptions
{
    public string SecretKey { get; set; } = "";
    public string WebhookSecret { get; set; } = "";
    public string PriceId { get; set; } = "";
    public string SuccessUrl { get; set; } = "https://statera-ai.com/billing/success";
    public string CancelUrl { get; set; } = "https://statera-ai.com/trial-expired";
}

public static class BillingEndpoints
{
    public static RouteGroupBuilder MapBillingEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/billing").WithTags("Billing");

        // POST /api/v1/billing/checkout-session
        // Creates a Stripe Checkout Session and returns the redirect URL.
        g.MapPost("/checkout-session", async (
            HttpContext ctx,
            [FromServices] AppDbContext db,
            [FromServices] IOptions<StripeOptions> opts,
            CancellationToken ct) =>
        {
            var stripeOpts = opts.Value;
            var role = ctx.User.FindFirstValue("system_role");
            if (role is not ("FacilityAdmin" or "Owner")) return Results.Forbid();
            var facilityIdStr = ctx.Request.Query["facilityId"].ToString();
            if (!Guid.TryParse(facilityIdStr, out var facilityId))
                return Results.BadRequest(new { error = "No facility associated with this account" });

            if (!ctx.User.HasClaim("facility_id", facilityId.ToString())) return Results.Forbid();
            if (ctx.Request.Query["plan"] != "Growth") return Results.BadRequest();
            if (!stripeOpts.SecretKey.StartsWith("sk_test_", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(stripeOpts.WebhookSecret)
                || !stripeOpts.PriceId.StartsWith("price_", StringComparison.Ordinal))
                return Results.StatusCode(503);
            StripeConfiguration.ApiKey = stripeOpts.SecretKey;
            var facility = await db.Facilities.FirstOrDefaultAsync(f => f.Id == facilityId, ct);
            if (facility is null)
                return Results.NotFound(new { error = "Facility not found" });

            if (facility.PlanStatus == Statera.Domain.PlanStatus.Active ||
                facility.StripeSubscriptionId != null)
                return Results.Conflict(new { error = "Existing subscription requires billing support." });

            var email = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Email) ?? "";

            // Reuse existing Stripe customer if available
            string? customerId = facility.StripeCustomerId;
            if (string.IsNullOrWhiteSpace(customerId))
            {
                var customerService = new CustomerService();
                var customer = await customerService.CreateAsync(new CustomerCreateOptions
                {
                    Email = email,
                    Name = facility.Name,
                    Metadata = new Dictionary<string, string> { ["facility_id"] = facilityId.ToString(), ["price_id"] = stripeOpts.PriceId }
                }, cancellationToken: ct);
                customerId = customer.Id;
                facility.StripeCustomerId = customerId;
                await db.SaveChangesAsync(ct);
            }

            var sessionService = new SessionService();
            var session = await sessionService.CreateAsync(new SessionCreateOptions
            {
                Customer = customerId,
                Mode = "subscription",
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions { Price = stripeOpts.PriceId, Quantity = 1 }
                },
                SuccessUrl = stripeOpts.SuccessUrl + "?session_id={CHECKOUT_SESSION_ID}",
                CancelUrl = stripeOpts.CancelUrl,
                Metadata = new Dictionary<string, string> { ["facility_id"] = facilityId.ToString(), ["price_id"] = stripeOpts.PriceId },
                SubscriptionData = new SessionSubscriptionDataOptions
                {
                    Metadata = new Dictionary<string, string> { ["facility_id"] = facilityId.ToString(), ["price_id"] = stripeOpts.PriceId }
                }
            }, cancellationToken: ct);

            return Results.Ok(new { url = session.Url });
        })
        .RequireAuthorization();

        // POST /api/v1/billing/webhook
        // Stripe sends events here. No JWT auth — validated by Stripe signature.
        g.MapPost("/webhook", async (
            HttpContext ctx,
            [FromServices] AppDbContext db,
            [FromServices] IOptions<StripeOptions> opts,
            CancellationToken ct) =>
        {
            var stripeOpts = opts.Value;
            if (string.IsNullOrWhiteSpace(stripeOpts.WebhookSecret)) return Results.StatusCode(503);

            string json;
            using (var reader = new System.IO.StreamReader(ctx.Request.Body))
                json = await reader.ReadToEndAsync(ct);

            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(
                    json,
                    ctx.Request.Headers["Stripe-Signature"],
                    stripeOpts.WebhookSecret);
            }
            catch (StripeException)
            {
                return Results.BadRequest(new { error = "Invalid webhook signature" });
            }

            // Paid enrollment stays closed until reconciliation and durable event processing are implemented.
            if (stripeEvent.Livemode) return Results.StatusCode(503);
            switch (stripeEvent.Type)
            {
                case EventTypes.CheckoutSessionCompleted:
                {
                    var session = stripeEvent.Data.Object as Session;
                    if (session is { Mode: "subscription", PaymentStatus: "paid", SubscriptionId: not null, CustomerId: not null }
                        && session.Metadata?.GetValueOrDefault("price_id") == stripeOpts.PriceId
                        && !string.IsNullOrEmpty(stripeOpts.PriceId)
                        && session.Metadata?.TryGetValue("facility_id", out var fid) == true
                        && Guid.TryParse(fid, out var facilityId))
                    {
                        var facility = await db.Facilities.FirstOrDefaultAsync(f => f.Id == facilityId, ct);
                        if (facility is not null && facility.StripeCustomerId == session.CustomerId &&
                            facility.StripeSubscriptionId == null)
                        {
                            facility.PlanTier = Statera.Domain.PlanTier.Growth;
                            facility.PlanStatus = Statera.Domain.PlanStatus.Active;
                            facility.StripeCustomerId = session.CustomerId;
                            facility.StripeSubscriptionId = session.SubscriptionId;
                            await db.SaveChangesAsync(ct);
                        }
                    }
                    break;
                }

                case EventTypes.CustomerSubscriptionDeleted:
                case EventTypes.CustomerSubscriptionUpdated:
                {
                    var subscription = stripeEvent.Data.Object as Subscription;
                    if (subscription?.Metadata?.TryGetValue("facility_id", out var fid) == true
                        && Guid.TryParse(fid, out var facilityId))
                    {
                        var facility = await db.Facilities.FirstOrDefaultAsync(f => f.Id == facilityId, ct);
                        if (facility is not null && facility.StripeSubscriptionId == subscription.Id &&
                            facility.StripeCustomerId == subscription.CustomerId)
                        {
                            if (stripeEvent.Type == EventTypes.CustomerSubscriptionDeleted
                                || subscription.Status == "canceled")
                            {
                                facility.PlanStatus = Statera.Domain.PlanStatus.Cancelled;
                            }
                            else if (subscription.Status is "past_due" or "unpaid" && facility.PlanStatus != Statera.Domain.PlanStatus.Cancelled)
                            {
                                facility.PlanStatus = Statera.Domain.PlanStatus.Expired;
                            }
                            await db.SaveChangesAsync(ct);
                        }
                    }
                    break;
                }

                case EventTypes.InvoicePaid:
                case EventTypes.InvoicePaymentFailed:
                {
                    var invoice = stripeEvent.Data.Object as Invoice;
                    if (invoice?.SubscriptionId is not null)
                    {
                        var facility = await db.Facilities
                            .FirstOrDefaultAsync(f => f.StripeSubscriptionId == invoice.SubscriptionId, ct);
                        if (facility is not null && facility.StripeCustomerId == invoice.CustomerId &&
                            facility.PlanStatus != Statera.Domain.PlanStatus.Cancelled)
                        {
                            facility.PlanStatus = stripeEvent.Type == EventTypes.InvoicePaid && invoice.Paid
                                ? Statera.Domain.PlanStatus.Active : Statera.Domain.PlanStatus.Expired;
                            await db.SaveChangesAsync(ct);
                        }
                    }
                    break;
                }
            }

            return Results.Ok(new { received = true });
        });

        return v1;
    }
}
