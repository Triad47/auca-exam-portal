using AucaExamPortal.Application.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AucaExamPortal.Web.Api;

[ApiController]
[Route("api/v1/branding")]
public sealed class BrandingController(PortalSettingsService settings) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var portal = await settings.GetAsync(cancellationToken);
        return Ok(new
        {
            portal.InstitutionName, portal.ShortName,
            logoUrl = portal.HasCustomLogo ? $"/branding/logo?v={portal.LogoVersion}" : "/images/auca-logo-256.png",
        });
    }

    [HttpGet("/api/v1/presentation")]
    [Authorize]
    public async Task<IActionResult> Presentation(CancellationToken cancellationToken)
    {
        var portal = await settings.GetAsync(cancellationToken);
        return Ok(new { portal.AcademicYear, portal.Semester, portal.AnnouncementEnabled, portal.Announcement });
    }
}
