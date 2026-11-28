using HabitTrackerShared;
using HabitTrackerWeb.Services;
using Microsoft.AspNetCore.Mvc;

namespace HabitTrackerWeb.Controllers;

// Koda izstrādē tika izmantots ChatGPT.
public class HabitsController : Controller
{
    private readonly HabitApiClient _apiClient;

    public HabitsController(HabitApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    // Ielādē lietotāja ieradumus no API un nodod sarakstu skatam.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            List<HabitData> habits = await _apiClient.GetHabitsAsync();
            return View(habits);
        }
        catch (InvalidOperationException exception)
        {
            // Ja ieradumus nevar ielādēt, skatā parāda kļūdas paziņojumu.
            ViewData["ErrorMessage"] = exception.Message;
            return View(new List<HabitData>());
        }
    }

    // Pēc ID ielādē izvēlēto ieradumu kopā ar tā izpildes vēsturi.
    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        try
        {
            HabitData habit = await _apiClient.GetHabitAsync(id);
            return View(habit);
        }
        catch (InvalidOperationException exception)
        {
            ViewData["ErrorMessage"] = exception.Message;
            return View();
        }
    }

    // Atver jauna ieraduma formu ar ikdienas biežumu.
    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateHabitData { Frequency = "Diena" });
    }

    // Nosūta jaunā ieraduma datus uz API un atgriežas sarakstā.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Frequency,ScheduledDays")] CreateHabitData data)
    {
        if (string.IsNullOrWhiteSpace(data.Name))
        {
            ModelState.AddModelError(nameof(data.Name), "Ievadiet ieraduma nosaukumu.");
        }

        if (data.Frequency == "NedelasDienas" &&
            (data.ScheduledDays is null || data.ScheduledDays.Length == 0))
        {
            ModelState.AddModelError(
                nameof(data.ScheduledDays), "Izvēlieties vismaz vienu nedēļas dienu.");
        }

        if (!ModelState.IsValid)
        {
            return View(data);
        }

        try
        {
            await _apiClient.CreateAsync(data);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException exception)
        {
            // Atver formu vēlreiz, saglabājot lietotāja ievadītos datus.
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(data);
        }
    }

    // Ielādē izvēlētā ieraduma datus labošanas formā.
    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        try
        {
            HabitData habit = await _apiClient.GetHabitAsync(id);

            if (habit.isArchived)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewData["HabitId"] = habit.ID;

            return View(new CreateHabitData
            {
                Name = habit.Name,
                Description = habit.Description,
                Frequency = habit.Frequency,
                ScheduledDays = habit.ScheduledDays
            });
        }
        catch (InvalidOperationException exception)
        {
            ViewData["ErrorMessage"] = exception.Message;
            return View("Details");
        }
    }

    // Nosūta izmaiņas uz API un atver ieraduma detaļas.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] string id,
        [Bind("Name,Description,Frequency,ScheduledDays")] CreateHabitData data)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        // Saglabā ID, lai pēc kļūdas formu varētu iesniegt vēlreiz.
        ViewData["HabitId"] = id;

        if (string.IsNullOrWhiteSpace(data.Name))
        {
            ModelState.AddModelError(nameof(data.Name), "Ievadiet ieraduma nosaukumu.");
        }

        if (data.Frequency == "NedelasDienas" &&
            (data.ScheduledDays is null || data.ScheduledDays.Length == 0))
        {
            ModelState.AddModelError(
                nameof(data.ScheduledDays), "Izvēlieties vismaz vienu nedēļas dienu.");
        }

        if (!ModelState.IsValid)
        {
            return View(data);
        }

        try
        {
            await _apiClient.UpdateAsync(id, new UpdateHabitData
            {
                Name = data.Name,
                Description = data.Description,
                Frequency = data.Frequency,
                ScheduledDays = data.ScheduledDays
            });

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(data);
        }
    }

    // Atzīmē ieradumu kā izpildītu šodien un atver tā detaļas.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete([FromRoute] string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        try
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            await _apiClient.MarkCompletedAsync(id, today);
        }
        catch (InvalidOperationException exception)
        {
            // Saglabā kļūdas paziņojumu, lai to parādītu pēc pāradresācijas.
            TempData["CompletionError"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // Arhivē ieradumu ar API un atver tā detaļas.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive([FromRoute] string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return NotFound();
        }

        try
        {
            await _apiClient.ArchiveAsync(id);
        }
        catch (InvalidOperationException exception)
        {
            // Kļūdas paziņojumu parāda pēc atgriešanās detaļu lapā.
            TempData["ArchiveError"] = exception.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

}
