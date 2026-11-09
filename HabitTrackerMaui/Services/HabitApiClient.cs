using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HabitTrackerShared;

namespace HabitTrackerMaui.Services;

// Koda izstrādē tika izmantots ChatGPT.
// Sūta pieprasījumus ieradumu pārvaldības API.
public sealed class HabitApiClient
{
    private readonly HttpClient _httpClient;

    public HabitApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<List<HabitData>> GetHabitsAsync()
    {
        return SendAsync<List<HabitData>>(HttpMethod.Get, "api/habits");
    }

    public Task<HabitData> GetHabitAsync(string habitId)
    {
        return SendAsync<HabitData>(HttpMethod.Get,
            $"api/habits/{Uri.EscapeDataString(habitId)}");
    }

    // Nosūta izpildes datumu un saņem ieradumu ar atjaunotu vēsturi.
    public Task<HabitData> MarkCompletedAsync(string habitId, DateOnly date)
    {
        string dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string path = $"api/habits/{Uri.EscapeDataString(habitId)}/completions/{dateText}";

        return SendAsync<HabitData>(HttpMethod.Put, path);
    }

    // Arhivē ieradumu serverī un saņem atjaunotos datus.
    public Task<HabitData> ArchiveAsync(string habitId)
    {
        return SendAsync<HabitData>(HttpMethod.Put,
            $"api/habits/{Uri.EscapeDataString(habitId)}/archive");
    }

    // Nosūta jauna ieraduma datus un saņem servera piešķirto ID.
    public Task<HabitData> CreateAsync(CreateHabitData data)
    {
        return SendAsync<HabitData>(
            HttpMethod.Post, "api/habits", JsonContent.Create(data));
    }

    // Saglabā esošā ieraduma labojumus.
    public Task<HabitData> UpdateAsync(string habitId, UpdateHabitData data)
    {
        return SendAsync<HabitData>(
            HttpMethod.Put, $"api/habits/{Uri.EscapeDataString(habitId)}",
            JsonContent.Create(data));
    }

    // Nolasa API atbildi un sagatavo lietotājam saprotamus kļūdu ziņojumus.
    private async Task<T> SendAsync<T>(
        HttpMethod method, string path, HttpContent? content = null) where T : class
    {
        try
        {
            using var request = new HttpRequestMessage(method, path)
            {
                Content = content
            };

            using var response = await _httpClient.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException("Ieradums nav atrasts.");

            if (!response.IsSuccessStatusCode)
            {
                // Parāda servera paskaidrojumu, ja tas ir pieejams.
                if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
                {
                    var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
                    if (problem.ValueKind == JsonValueKind.Object &&
                        problem.TryGetProperty("detail", out var detail) &&
                        detail.ValueKind == JsonValueKind.String)
                    {
                        throw new InvalidOperationException(detail.GetString());
                    }
                }

                throw new InvalidOperationException(
                    $"Serveris atgrieza kļūdu ({(int)response.StatusCode}).");
            }

            return await response.Content.ReadFromJsonAsync<T>()
                ?? throw new InvalidOperationException("Serveris neatgrieza datus.");
        }
        catch (HttpRequestException exception) when (exception.StatusCode is null)
        {
            throw new InvalidOperationException("Neizdevās sazināties ar serveri.", exception);
        }
        catch (OperationCanceledException exception)
        {
            throw new InvalidOperationException("Serveris neatbildēja laikus.", exception);
        }
        catch (Exception exception) when (exception.Message == "Socket closed")
        {
            throw new InvalidOperationException("Neizdevās sazināties ar serveri.", exception);
        }
    }
}