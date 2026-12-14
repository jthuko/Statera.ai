using Microsoft.EntityFrameworkCore;
using Statera.Domain;
using Statera.Infrastructure;

namespace Statera.Api.Authorization;

// Resolve the requested facility from the route or the persisted resource.
// Do not use the first membership as a substitute for the requested facility.
public sealed class FacilityScopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var ctx = invocation.HttpContext;
        var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
        var user = ctx.User;
        var role = user.FindFirst("system_role")?.Value;
        var owner = role == "Owner";
        var staff = role == "Staff";
        var write = !HttpMethods.IsGet(ctx.Request.Method);
        var route = ctx.Request.Path.Value!.TrimEnd('/').ToLowerInvariant();
        var parts = route.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var module = parts[2];
        if (!owner && !staff && role != "FacilityAdmin") return Results.Forbid();

        if (staff && module == "facilities" && parts.Length > 3 && !route.Contains("/open-shifts")) return Results.Forbid();
        if (staff && (module is "forecast" or "scheduler" or "constraints" ||
            (write && (module is "facilities" or "units" or "staff" or "assignments") && !route.Contains("/open-shifts")) ||
            (module == "timeoff" && HttpMethods.IsPatch(ctx.Request.Method))))
            return Results.Forbid();

        if (module == "roles" && write && !owner) return Results.Forbid();
        if (staff && module is "schedules" or "templates" or "demand-templates") return Results.Forbid();
        if (staff && module == "open-shifts" && !(route.EndsWith("/my-requests") ||
            (HttpMethods.IsPost(ctx.Request.Method) && route.EndsWith("/requests")) ||
            (HttpMethods.IsDelete(ctx.Request.Method) && ctx.Request.RouteValues.ContainsKey("reqId"))))
            return Results.Forbid();
        if (!owner && (route.EndsWith("/grant-admin") || route.EndsWith("/reset-password")))
            return Results.Forbid();

        var allowed = user.FindAll("facility_id").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<Guid>();
        Guid? staffId = null;
        Guid? unitId = null;
        Guid? resourceFacility = null;
        if (Guid.TryParse(ctx.Request.RouteValues["facilityId"]?.ToString(), out var facilityId)) ids.Add(facilityId);
        // Only use query fields actually bound by this endpoint.
        var parameters = ctx.GetEndpoint()?.Metadata.GetMetadata<System.Reflection.MethodInfo>()?.GetParameters();
        bool Binds(string name) => parameters?.Any(p => p.Name == name) == true;
        if (Binds("facilityId") && Guid.TryParse(ctx.Request.Query["facilityId"], out var queryFacility)) ids.Add(queryFacility);
        if (Binds("staffId") && Guid.TryParse(ctx.Request.Query["staffId"], out var queryStaff)) staffId = queryStaff;
        if (Binds("unitId") && Guid.TryParse(ctx.Request.Query["unitId"], out var queryUnit)) unitId = queryUnit;
        foreach (var arg in invocation.Arguments)
        {
            if (arg is null || arg.GetType().Assembly != typeof(FacilityScopeFilter).Assembly) continue;
            var type = arg.GetType();
            if (Guid.TryParse(type.GetProperty("FacilityId")?.GetValue(arg)?.ToString(), out var bodyFacility)) ids.Add(bodyFacility);
            if (type.GetProperty("StaffId")?.GetValue(arg) is Guid bodyStaff) staffId = bodyStaff;
            if (Guid.TryParse(type.GetProperty("UnitId")?.GetValue(arg)?.ToString(), out var bodyUnit)) unitId = bodyUnit;
        }
        if (Guid.TryParse(ctx.Request.RouteValues["id"]?.ToString(), out var id))
        {
            if (module == "units") unitId = id;
            if (module is "schedules" or "templates" or "open-shifts")
            {
                var stored = module switch
                {
                    "schedules" => await db.Schedules.Where(x => x.Id == id).Select(x => (Guid?)x.FacilityId).SingleOrDefaultAsync(),
                    "templates" => await db.ShiftTemplates.Where(x => x.Id == id).Select(x => (Guid?)x.FacilityId).SingleOrDefaultAsync(),
                    _ => await db.OpenShifts.Where(x => x.Id == id).Select(x => (Guid?)x.FacilityId).SingleOrDefaultAsync()
                };
                if (!stored.HasValue) return Results.NotFound();
                ids.Add(stored.Value);
            }
            if (module == "demand-templates")
            {
                var templateFacility = await db.DemandTemplates.Where(t => t.Id == id).Select(t => (Guid?)t.FacilityId).SingleOrDefaultAsync();
                if (!templateFacility.HasValue) return Results.NotFound();
                ids.Add(templateFacility.Value);
            }
            if (module == "timeclock")
            {
                var entry = await db.TimeClockEntries.Where(t => t.Id == id).Select(t => new {t.StaffId,t.FacilityId}).SingleOrDefaultAsync();
                if (entry == null) return Results.NotFound();
                if (staff && (user.FindFirst("staff_id")?.Value != entry.StaffId.ToString() || !route.EndsWith("/correction"))) return Results.Forbid();
                ids.Add(entry.FacilityId);
                staffId = entry.StaffId;
            }
            if (module == "staff") staffId = id;
            if (module == "timeoff")
                staffId = await db.TimeOffRequests.Where(t => t.Id == id).Select(t => (Guid?)t.StaffId).SingleOrDefaultAsync();
            if (module == "assignments")
            {
                var row = await db.Assignments.Where(a => a.Id == id).Select(a => new { a.StaffId, a.FacilityId }).SingleOrDefaultAsync();
                if (row == null) return Results.NotFound();
                if (staff && user.FindFirst("staff_id")?.Value != row.StaffId.ToString()) return Results.Forbid();
                ids.Add(row.FacilityId);
            }
        }
        if (staff && module == "timeclock" && !staffId.HasValue && (route.EndsWith("/active") || HttpMethods.IsPost(ctx.Request.Method)) &&
            Guid.TryParse(user.FindFirst("staff_id")?.Value, out var self)) staffId = self;
        if (staff && module == "timeclock" && !Guid.TryParse(ctx.Request.RouteValues["id"]?.ToString(), out _) &&
            (staffId == null || user.FindFirst("staff_id")?.Value != staffId.ToString())) return Results.Forbid();
        if (staff && (module is "assignments" or "timeoff" or "staff") && !route.EndsWith("/me"))
        {
            if (staffId == null || user.FindFirst("staff_id")?.Value != staffId.ToString()) return Results.Forbid();
        }
        if (module == "staff" && route.EndsWith("/me") && Guid.TryParse(user.FindFirst("staff_id")?.Value, out var profileId))
            staffId = profileId;
        if (staffId.HasValue)
        {
            resourceFacility = await db.Staff.Where(s => s.Id == staffId).Select(s => (Guid?)s.FacilityId).SingleOrDefaultAsync();
            if (!resourceFacility.HasValue) return Results.NotFound();
            ids.Add(resourceFacility.Value);
        }
        if (unitId.HasValue)
        {
            resourceFacility = await db.Units.Where(u => u.Id == unitId).Select(u => (Guid?)u.FacilityId).SingleOrDefaultAsync();
            if (!resourceFacility.HasValue) return Results.NotFound();
            ids.Add(resourceFacility.Value);
        }
        if (!owner && (module is "staff" or "assignments" or "timeoff" or "timeclock") &&
            !route.EndsWith("/me") && ids.Count == 0)
            return Results.Forbid();
        if (module == "chat" && ids.Count == 0 && allowed.Count == 1 && Guid.TryParse(allowed.Single(), out var memberFacility)) ids.Add(memberFacility);
        if (!owner && (module is "scheduler" or "templates" or "schedules" or "forecast") && ids.Count == 0) return Results.Forbid();
        if (ids.Count > 1) return Results.Forbid();
        if (ids.Count == 1)
        {
            var target = ids.Single();
            if (!owner && !allowed.Contains(target.ToString())) return Results.Forbid();
            var facility = await db.Facilities.AsNoTracking().SingleOrDefaultAsync(f => f.Id == target);
            if (facility == null) return Results.NotFound();
            var trial = facility.PlanStatus == PlanStatus.Trial;
            var development = ctx.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();
            if (facility.PlanStatus != PlanStatus.Active && !(trial &&
                (facility.TrialEndsUtc > DateTime.UtcNow || (development && facility.TrialEndsUtc == null))))
                return Results.StatusCode(StatusCodes.Status402PaymentRequired);
            ctx.Items[typeof(TierEnforcement)] = trial || facility.PlanTier != PlanTier.Starter;
        }
        return await next(invocation);
    }
}
