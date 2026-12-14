using Microsoft.EntityFrameworkCore;
using Statera.Infrastructure;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Statera.Api.Endpoints;

public static class LeadEndpoints
{
    public record Submission(string? FullName, string? Email, string? Phone, string? Facility,
        string? FacilityType, int Employees, string? Message, string? Ref, string? Website,
        string? UtmSource, string? UtmMedium, string? UtmCampaign, string? UtmTerm, string? UtmContent);
    public record Change(string Status);

    public static void MapLeads(this RouteGroupBuilder api)
    {
        var leads = api.MapGroup("/leads");
        leads.MapPost("/", async (Submission input, AppDbContext db, CancellationToken ct) =>
        {
            var email = input.Email?.Trim() ?? "";
            var phone = input.Phone?.Trim() ?? "";
            static bool Invalid(string? s, int max) => string.IsNullOrWhiteSpace(s) ||
                s.Length > max || s.Any(char.IsControl);
            if (!string.IsNullOrEmpty(input.Website) || Invalid(input.FullName, 100) ||
                Invalid(input.Facility, 150) || Invalid(input.FacilityType, 80) ||
                Invalid(email, 254) || !MailAddress.TryCreate(email, out var address) ||
                address.Address != email || !address.Host.Contains('.') ||
                !Regex.IsMatch(phone, @"\A[0-9 +().-]{7,32}\z") || phone.Count(char.IsDigit) is < 7 or > 15 ||
                input.Employees is < 1 or > 1000000 || input.Message?.Length > 1000 ||
                !Regex.IsMatch(input.Ref ?? "", @"\A[A-Za-z0-9_-]{0,48}\z") ||
                new[] { input.UtmSource, input.UtmMedium, input.UtmCampaign, input.UtmTerm, input.UtmContent }
                    .Any(s => s != null && (s.Length > 120 || s.Any(char.IsControl))))
                return Results.BadRequest();

            db.DemoLeads.Add(new DemoLead
            {
                FullName = input.FullName!.Trim(), Email = email, Phone = phone,
                Facility = input.Facility!.Trim(), FacilityType = input.FacilityType!.Trim(),
                Employees = input.Employees, Message = input.Message?.Trim(), Ref = input.Ref,
                UtmSource = input.UtmSource, UtmMedium = input.UtmMedium,
                UtmCampaign = input.UtmCampaign, UtmTerm = input.UtmTerm, UtmContent = input.UtmContent
            });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireRateLimiting("public-form").WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(16384));

        leads.MapGet("/", async (int? page, AppDbContext db, CancellationToken ct) =>
            await db.DemoLeads.AsNoTracking().OrderByDescending(l => l.SubmittedUtc).ThenBy(l => l.Id)
                .Skip(Math.Clamp(page ?? 0, 0, 1000000) * 50).Take(50).ToListAsync(ct))
            .RequireAuthorization("OwnerOnly");
        leads.MapPatch("/{id:guid}", async (Guid id, Change change, AppDbContext db, CancellationToken ct) =>
        {
            if (change.Status is not ("New" or "Contacted" or "Scheduled" or "Closed")) return Results.BadRequest();
            var lead = await db.DemoLeads.SingleOrDefaultAsync(l => l.Id == id, ct);
            if (lead == null) return Results.NotFound();
            lead.Status = change.Status;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization("OwnerOnly");
    }
}

