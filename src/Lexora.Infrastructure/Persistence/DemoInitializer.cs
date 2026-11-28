using Lexora.Domain.Matters;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lexora.Infrastructure.Persistence;

public static class DemoInitializer
{
    public const string Email = "admin@lexora.example";

    public static async Task SeedAsync(WorkspaceDb db, UserManager<AdminUser> users,
        RoleManager<IdentityRole<Guid>> roles, string password, DateTimeOffset now)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Serialize first-run seeders. A failed seed rolls back identity and matters together.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(31704001)");
        if (!await roles.RoleExistsAsync("Admin"))
            Ensure(await roles.CreateAsync(new IdentityRole<Guid>("Admin")));
        if (await users.FindByEmailAsync(Email) is null)
        {
            var admin = new AdminUser { UserName = Email, Email = Email, EmailConfirmed = true, DisplayName = "Avery Morgan" };
            Ensure(await users.CreateAsync(admin, password));
            Ensure(await users.AddToRoleAsync(admin, "Admin"));
        }

        if (!await db.Clients.AnyAsync())
        {
            var harbor = new Client("Harborline Studio");
            var alder = new Client("Alder & Finch");
            var vale = new Client("Vale Orchard Co.");
            var wren = new Client("Wrenfield Estate");
            var north = new Client("Northmere Works");
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            Matter Case(int index, Client client, string title, string practice, string summary,
                MatterStatus status, MatterPriority priority, int? due) =>
                new(client, $"LX-{today.Year}-{index:D3}", title, practice, summary, status, priority,
                    now.AddDays(index - 13), due.HasValue ? today.AddDays(due.Value) : null);

            db.Matters.AddRange(
                Case(6, harbor, "Harborline lease renewal", "Real estate", "Review the proposed renewal terms for the waterfront studio and prepare the tenant response.", MatterStatus.InReview, MatterPriority.High, 2),
                Case(5, alder, "Alder partnership agreement", "Corporate", "Prepare the founders’ partnership agreement and reconcile the latest ownership schedule.", MatterStatus.Open, MatterPriority.Normal, 5),
                Case(4, vale, "Orchard land transfer", "Property", "Coordinate the transfer of the north orchard parcel and confirm the closing documents.", MatterStatus.Open, MatterPriority.High, 1),
                Case(3, wren, "Wrenfield estate planning", "Private client", "Review the estate inventory and prepare the draft distribution schedule.", MatterStatus.InReview, MatterPriority.Normal, 14),
                Case(2, north, "Northmere supplier terms", "Commercial", "Consolidate the supplier terms for the new manufacturing agreement.", MatterStatus.Open, MatterPriority.Normal, null),
                Case(1, harbor, "Studio name registration", "Intellectual property", "The studio’s trade name registration has been completed and the file closed.", MatterStatus.Closed, MatterPriority.Normal, null));
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Admin setup failed: " + string.Join(", ", result.Errors.Select(e => e.Code)));
    }
}
