using MyHybridApp2.Application.ClassRecords;
using MyHybridApp2.Contracts.ClassRecords;
using System.Security.Claims;

namespace MyHybridApp2.Api.Endpoints;

internal static class SectionRecordEndpoints
{
    public static IEndpointRouteBuilder MapSectionRecordEndpoints(this IEndpointRouteBuilder app)
    {
        var sections = app.MapGroup("/api/sections/{sectionId}/records")
            .WithTags("Section Records")
            .RequireAuthorization("SchoolMember", "SchoolStaff");

        sections.MapGet("/", (
                string sectionId,
                DateOnly date,
                ISectionRecordService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
                service.GetAsync(GetSchoolId(user), sectionId, date, ct))
            .WithName("GetSectionRecords")
            .WithSummary("Get attendance and diary entries for a section")
            .WithDescription("Returns the demo roster and saved records for the requested date.")
            .Produces<SectionRecordsResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        sections.MapPut("/attendance", async (
                string sectionId,
                SaveSectionAttendanceRequest request,
                ISectionRecordService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
                TypedResults.Ok(await service.SaveAttendanceAsync(
                    GetSchoolId(user),
                    sectionId,
                    request,
                    ct)))
            .WithName("SaveSectionAttendance")
            .WithSummary("Save attendance for a section")
            .WithDescription("Saves the attendance state for every student in the section on the requested date.")
            .Produces<SectionRecordSaveResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("SchoolStaff");

        sections.MapPut("/diary", async (
                string sectionId,
                SaveSectionDiaryRequest request,
                ISectionRecordService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
                TypedResults.Ok(await service.SaveDiaryAsync(
                    GetSchoolId(user),
                    sectionId,
                    request,
                    ct)))
            .WithName("SaveSectionDiary")
            .WithSummary("Save a diary note for selected students")
            .WithDescription("Saves the note for each selected student on the requested date.")
            .Produces<SectionRecordSaveResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("SchoolStaff");

        return app;
    }

    private static string GetSchoolId(ClaimsPrincipal user) =>
        user.FindFirstValue("school_id")
        ?? throw new InvalidOperationException("The authenticated user has no school_id claim.");
}
