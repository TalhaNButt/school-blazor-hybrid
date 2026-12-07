using System.Security.Claims;
using MyHybridApp2.Application.Calendar;
using MyHybridApp2.Contracts.Calendar;

namespace MyHybridApp2.Api.Endpoints;

internal static class CalendarEventEndpoints
{
    public static IEndpointRouteBuilder MapCalendarEventEndpoints(this IEndpointRouteBuilder app)
    {
        var events = app.MapGroup("/api/calendar-events")
            .WithTags("Calendar Events")
            .RequireAuthorization();

        events.MapGet("/", (
                ICalendarEventService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
                service.GetAllAsync(GetIdentitySubject(user), ct))
            .WithName("GetCalendarEvents")
            .WithSummary("Get all calendar events")
            .WithDescription("Returns calendar events ordered by start time.")
            .Produces<IReadOnlyList<CalendarEventResponse>>(StatusCodes.Status200OK);

        events.MapGet("/{id:guid}", (
                Guid id,
                ICalendarEventService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
                service.GetByIdAsync(id, GetIdentitySubject(user), ct))
            .WithName("GetCalendarEventById")
            .WithSummary("Get a calendar event by ID")
            .WithDescription("Returns one calendar event.")
            .Produces<CalendarEventResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        events.MapPost("/", async (
                CreateCalendarEventRequest request,
                ICalendarEventService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
            {
                var calendarEvent = await service.CreateAsync(request, GetIdentitySubject(user), ct);
                return TypedResults.CreatedAtRoute(calendarEvent, "GetCalendarEventById", new { id = calendarEvent.Id });
            })
            .WithName("CreateCalendarEvent")
            .WithSummary("Create a calendar event")
            .WithDescription("Creates an event for the authenticated user and returns its resource URL.")
            .Produces<CalendarEventResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        events.MapPut("/{id:guid}", async (
                Guid id,
                UpdateCalendarEventRequest request,
                ICalendarEventService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
                TypedResults.Ok(await service.UpdateAsync(id, request, GetIdentitySubject(user), ct)))
            .WithName("UpdateCalendarEvent")
            .WithSummary("Update a calendar event")
            .WithDescription("Updates a calendar event created by the authenticated user.")
            .Produces<CalendarEventResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        events.MapDelete("/{id:guid}", async (
                Guid id,
                ICalendarEventService service,
                ClaimsPrincipal user,
                CancellationToken ct) =>
            {
                await service.DeleteAsync(id, GetIdentitySubject(user), ct);
                return TypedResults.NoContent();
            })
            .WithName("DeleteCalendarEvent")
            .WithSummary("Delete a calendar event")
            .WithDescription("Deletes a calendar event created by the authenticated user.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static string GetIdentitySubject(ClaimsPrincipal user) =>
        user.FindFirstValue("sub")
        ?? throw new InvalidOperationException("The authenticated user has no identity subject.");
}
