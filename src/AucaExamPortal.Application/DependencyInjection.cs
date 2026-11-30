using AucaExamPortal.Application.Academic;
using AucaExamPortal.Application.Attempts;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Application.Exams;
using AucaExamPortal.Application.Integrity;
using AucaExamPortal.Application.Notifications;
using AucaExamPortal.Application.QuestionBank;
using AucaExamPortal.Application.Grading;
using AucaExamPortal.Application.Home;
using AucaExamPortal.Application.Results;
using AucaExamPortal.Application.Scheduling;
using AucaExamPortal.Application.Users;
using Microsoft.Extensions.DependencyInjection;

namespace AucaExamPortal.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuditLog>();
        services.AddScoped<AcademicStructureService>();
        services.AddScoped<CourseService>();
        services.AddScoped<QuestionBankService>();
        services.AddScoped<QuestionModerationService>();
        services.AddScoped<ExamService>();
        services.AddScoped<ExamPaperService>();
        services.AddScoped<Settings.PortalSettingsService>();
        services.AddScoped<Integrity.ConductReportService>();
        services.AddScoped<Students.StudentRecordService>();
        services.AddScoped<Search.SearchService>();
        services.AddScoped<GradingService>();
        services.AddScoped<UserService>();
        services.AddScoped<Notifier>();
        services.AddScoped<ScheduleService>();
        services.AddScoped<AccommodationService>();
        services.AddScoped<ResultService>();
        services.AddScoped<AppealService>();
        services.AddScoped<TranscriptService>();
        services.AddScoped<AttemptService>();
        services.AddScoped<IntegrityService>();
        services.AddScoped<ExamMonitoringService>();
        services.AddScoped<HomeService>();
        services.AddScoped<InvigilationService>();
        services.AddScoped<IntegrityDefaultsService>();
        return services;
    }
}
