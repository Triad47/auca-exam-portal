using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Settings;
using AucaExamPortal.Domain.Scheduling;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.UnitTests.Settings;

public sealed class PortalSettingsTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ExamSession _session;

    public PortalSettingsTests()
    {
        _session = _world.AddSession(_world.Programming, TestWorld.Today.AddDays(-3), 120, _world.HallA);
    }

    private static PortalSettingsDto Settings(int appealDays = 0, bool emailResults = true, bool announce = false, string? text = null) =>
        new("Adventist University of Central Africa", "AUCA", "2026/2027", 1, appealDays, emailResults, true, 10, text, announce);

    private void SignInAsAdministrator()
    {
        var admin = _world.Database.AddUser("admin@auca.ac.rw");
        _world.Users.SetRole(admin.Id, Roles.Administrator);
        _world.SignInAs(admin);
    }

    [Fact]
    public async Task GetAsync_NothingSaved_ReturnsTheAucaDefaults()
    {
        var settings = await _world.PortalSettings().GetAsync(CancellationToken.None);

        Assert.Equal("AUCA", settings.ShortName);
        Assert.Equal(0, settings.AppealWindowDays);
        Assert.True(settings.EmailOnResultsPublished);
        Assert.False(settings.HasCustomLogo);
    }

    [Fact]
    public async Task SaveAsync_NotAdministrator_IsRefused()
    {
        _world.SignInAs(_world.Officer);

        var saved = await _world.PortalSettings().SaveAsync(Settings(appealDays: 7), CancellationToken.None);

        Assert.False(saved.Succeeded);
        Assert.Empty(_world.Database.CreateContext().PortalSettings);
    }

    [Fact]
    public async Task SaveAsync_AnnouncementTurnedOnWithoutText_IsRefused()
    {
        SignInAsAdministrator();

        var saved = await _world.PortalSettings().SaveAsync(Settings(announce: true), CancellationToken.None);

        Assert.False(saved.Succeeded);
    }

    [Fact]
    public async Task SaveAsync_Administrator_SavesAndReadsBack()
    {
        SignInAsAdministrator();

        var saved = await _world.PortalSettings().SaveAsync(Settings(appealDays: 7, announce: true, text: "Maintenance on Saturday."), CancellationToken.None);
        var settings = await _world.PortalSettings().GetAsync(CancellationToken.None);

        Assert.True(saved.Succeeded, saved.Error);
        Assert.Equal(7, settings.AppealWindowDays);
        Assert.Equal(10, settings.MinimumPasswordLength);
        Assert.True(settings.AnnouncementEnabled);
        Assert.Equal("Maintenance on Saturday.", settings.Announcement);
    }

    [Fact]
    public async Task SaveLogoAsync_FileThatIsNotReallyAnImage_IsRefused()
    {
        SignInAsAdministrator();

        var saved = await _world.PortalSettings().SaveLogoAsync("<svg onload=alert(1)>"u8.ToArray(), "image/png", CancellationToken.None);

        Assert.False(saved.Succeeded);
    }

    [Fact]
    public async Task SaveLogoAsync_Png_IsStoredAndServed()
    {
        SignInAsAdministrator();
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];

        var saved = await _world.PortalSettings().SaveLogoAsync(png, "image/png", CancellationToken.None);
        var logo = await _world.PortalSettings().GetLogoAsync(CancellationToken.None);

        Assert.True(saved.Succeeded, saved.Error);
        Assert.Equal(png, logo!.Bytes);
        Assert.True((await _world.PortalSettings().GetAsync(CancellationToken.None)).HasCustomLogo);
    }

    [Fact]
    public async Task PublishAsync_EmailsTurnedOff_QueuesNoEmail()
    {
        SignInAsAdministrator();
        await _world.PortalSettings().SaveAsync(Settings(emailResults: false), CancellationToken.None);
        await RecordAndPublishAsync();

        Assert.Equal(0, await _world.Database.CreateContext().EmailMessages.CountAsync());
    }

    [Fact]
    public async Task SubmitAppealAsync_AfterTheDeadline_IsRefused()
    {
        SignInAsAdministrator();
        await _world.PortalSettings().SaveAsync(Settings(appealDays: 7), CancellationToken.None);
        await RecordAndPublishAsync();
        _world.Clock.Now = TestWorld.Today.AddDays(8);
        _world.SignInAs(_world.Alice);

        var appealed = await _world.Appeals().SubmitAsync(_session.Id, "Question 2 deserves more marks.", CancellationToken.None);

        Assert.False(appealed.Succeeded);
        Assert.StartsWith("Appeals for this exam closed", appealed.Error);
    }

    [Fact]
    public async Task SubmitAppealAsync_WithinTheDeadline_IsAccepted()
    {
        SignInAsAdministrator();
        await _world.PortalSettings().SaveAsync(Settings(appealDays: 7), CancellationToken.None);
        await RecordAndPublishAsync();
        _world.Clock.Now = TestWorld.Today.AddDays(6);
        _world.SignInAs(_world.Alice);

        var appealed = await _world.Appeals().SubmitAsync(_session.Id, "Question 2 deserves more marks.", CancellationToken.None);

        Assert.True(appealed.Succeeded, appealed.Error);
    }

    private async Task RecordAndPublishAsync()
    {
        _world.SignInAs(_world.Lecturer);
        await _world.Results().RecordAsync(new RecordResultRequest(_session.Id, _world.Alice.Id, 64, 100, "Graded"), CancellationToken.None);
        _world.SignInAs(_world.Officer);
        var published = await _world.Results().PublishAsync(_session.Id, CancellationToken.None);
        Assert.True(published.Succeeded, published.Error);
    }

    public void Dispose() => _world.Dispose();
}
