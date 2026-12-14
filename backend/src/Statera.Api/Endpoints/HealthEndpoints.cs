using Microsoft.EntityFrameworkCore;
using Statera.Infrastructure;
﻿using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Statera.Api.Endpoints;

public static class HealthEndpoints
{
    public static RouteGroupBuilder MapHealthEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/health").WithTags("Health");
        g.MapGet("/live", () => Results.Ok(new { status = "alive" }));
        g.MapGet("/ready", async (AppDbContext db, CancellationToken ct) =>
        {
            try
            {
                if (await db.Database.CanConnectAsync(ct) &&
                    db.Database.GetMigrations().SequenceEqual(await db.Database.GetAppliedMigrationsAsync(ct)))
                    return Results.Ok(new { status = "ready" });
            }
            catch (System.Data.Common.DbException) { }
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        });
        return v1;
    }
}
