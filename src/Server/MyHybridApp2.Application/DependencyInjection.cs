using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using MyHybridApp2.Application.Calendar;
using MyHybridApp2.Application.ClassRecords;
using MyHybridApp2.Application.Posts;
using MyHybridApp2.Application.Schools;
using MyHybridApp2.Application.TeacherProfiles;
using MyHybridApp2.Application.UserProfiles;

namespace MyHybridApp2.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<ICalendarEventService, CalendarEventService>();
        services.AddScoped<ISectionRecordService, SectionRecordService>();
        services.AddScoped<GetPosts>();
        services.AddScoped<GetPostById>();
        services.AddScoped<CreatePost>();
        services.AddScoped<GetPostComments>();
        services.AddScoped<GetPostCommentById>();
        services.AddScoped<CreatePostComment>();
        services.AddScoped<InteractWithPost>();
        services.AddScoped<ITeacherProfileService, TeacherProfileService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<ISchoolSelectionService, SchoolSelectionService>();
        services.AddScoped<IParentChildService, ParentChildService>();
        services.AddScoped<IParentProfileService, ParentProfileService>();

        return services;
    }
}
