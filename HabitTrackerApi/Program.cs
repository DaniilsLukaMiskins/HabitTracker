using HabitTrackerApplication;
using HabitTrackerDomain;
using HabitTrackerInfrastructure;
using HabitTrackerInfrastructure.SqlServer;

using HabitTrackerShared;

// Koda izstrādē tika izmantots ChatGPT.

// Pagaidām API izmanto vienu testa lietotāju.
const string currentUserId = "user-1";

var builder = WebApplication.CreateBuilder(args);
// Reģistrē datubāzes kontekstu un SQL Server repozitoriju.
builder.Services.AddHabitDatabase();
builder.Services.AddScoped<HabitService>();

var app = builder.Build();

// Ielādē lietotāja ieradumus un atgriež tos JSON formātā.
app.MapGet("/api/habits", async (HabitService service) =>
{
    var habits = await service.GetHabitsAsync(currentUserId);
    return Results.Ok(habits);
});

// Atgriež ieraduma datus vai 404, ja ieradums nav atrasts.
app.MapGet("/api/habits/{id}", async (string id, HabitService service) =>
{
    var habit = await service.GetHabitAsync(currentUserId, id);

    return habit is null ? Results.NotFound() : Results.Ok(habit);
});

// Saglabā izpildi norādītajā datumā un atgriež atjaunoto ieradumu.
app.MapPut("/api/habits/{id}/completions/{date}",
    async (string id, DateOnly date, HabitService service) =>
    {
        try
        {
            var habit = await service.MarkCompletedAsync(currentUserId, id, date);
            return habit is null ? Results.NotFound() : Results.Ok(habit);
        }
        catch (InvalidOperationException exception)
        {
            // Atgriež 409, ja ieradums ir arhivēts vai izpilde jau ir atzīmēta.
            return Results.Problem(detail: exception.Message, statusCode: 409);
        }
    });

// Arhivē ieradumu vai atgriež 404, ja ieradums nav atrasts.
app.MapPut("/api/habits/{id}/archive", async (string id, HabitService service) =>
{
    var habit = await service.ArchiveAsync(currentUserId, id);
    return habit is null ? Results.NotFound() : Results.Ok(habit);
});

// Izveido ieradumu un norāda tā adresi atbildes Location galvenē.
app.MapPost("/api/habits", async (CreateHabitData data, HabitService service) =>
{
    try
    {
        var habit = await service.CreateAsync(currentUserId, data);
        return Results.Created($"/api/habits/{habit.ID}", habit);
    }
    catch (ArgumentException exception)
    {
        return Results.Problem(detail: exception.Message, statusCode: 400);
    }
});

// Saglabā ieraduma labojumus un atgriež atjaunotos datus.
app.MapPut("/api/habits/{id}",
    async (string id, UpdateHabitData data, HabitService service) =>
    {
        try
        {
            var habit = await service.UpdateAsync(currentUserId, id, data);
            return habit is null ? Results.NotFound() : Results.Ok(habit);
        }
        catch (ArgumentException exception)
        {
            return Results.Problem(detail: exception.Message, statusCode: 400);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(detail: exception.Message, statusCode: 409);
        }
        // Atgriež 409, ja ID jau pieder cita lietotāja ieradumam.
        catch (HabitStorageException exception)
        {
            return Results.Problem(detail: exception.Message, statusCode: 409);
        }
    });

app.Run();