using System.Security.Claims;
using AucaExamPortal.Domain.Users;
using Microsoft.AspNetCore.Authentication;

namespace AucaExamPortal.Web.Identity;

// Administrators run the whole portal, so their sign-in also carries every staff role. Pages, the menu, the live
// monitor hub and the services then treat them as exam officer, lecturer, moderator and invigilator. Never student.
public sealed class AdministratorRoles : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity { IsAuthenticated: true } identity || !principal.IsInRole(Roles.Administrator))
        {
            return Task.FromResult(principal);
        }

        foreach (var role in Roles.GrantedToAdministrators.Where(r => !principal.IsInRole(r)))
        {
            identity.AddClaim(new Claim(identity.RoleClaimType, role));
        }

        return Task.FromResult(principal);
    }
}
