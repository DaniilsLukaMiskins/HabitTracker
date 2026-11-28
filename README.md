\# Ieradumu pārvaldnieks — 4. mājas darbs



API saglabā ieradumus un to izpildes atzīmes SQL Server datubāzē.



\## Kā palaist projektu



1\. Atveriet `HabitTracker.sln` programmā Visual Studio. Projektam nepieciešams .NET 10.

2\. Palaidiet SQL Server Express. Ja instances nosaukums atšķiras no `.\\SQLEXPRESS`, mainiet `Server` vērtību failā `HabitTrackerInfrastructure.SqlServer/App.config`.

3\. Visual Studio atveriet \*\*Tools → NuGet Package Manager → Package Manager Console\*\* un izpildiet šo komandu, lai izveidotu datubāzi:



&#x20;  ```powershell

&#x20;  Update-Database -Project HabitTrackerInfrastructure.SqlServer -StartupProject HabitTrackerApi -Context HabitDbContext

&#x20;  ```



4\. No mapes, kurā atrodas `HabitTracker.sln`, palaidiet API:



&#x20;  ```powershell

&#x20;  dotnet run --project .\\HabitTrackerApi\\HabitTrackerApi.csproj --launch-profile http

&#x20;  ```



Ieradumu saraksts ir pieejams adresē \[http://localhost:5210/api/habits](http://localhost:5210/api/habits). Lai pārbaudītu mobilo lietotni, atstājiet API ieslēgtu un palaidiet `HabitTrackerMaui` Android emulatorā.



`HabitTrackerWeb` ir tīmekļa lietotnes sagatave.



## 5. mājas darbs — tīmekļa lietotne

Izveidojiet datubāzi un palaidiet `HabitTrackerApi`, kā aprakstīts iepriekš. Atstājiet API ieslēgtu. Otrā PowerShell logā no mapes, kurā atrodas `HabitTracker.sln`, palaidiet tīmekļa lietotni:

```powershell
dotnet run --project .\HabitTrackerWeb\HabitTrackerWeb.csproj
```

Pārlūkā atveriet adresi, kas norādīta rindā `Now listening on:`, un augšējā izvēlnē nospiediet **Ieradumi**.

Tīmekļa lietotnē var pievienot, apskatīt, labot un arhivēt ieradumus, kā arī atzīmēt to izpildi. Kolonnā **Šodien** var redzēt, kuri ieradumi šodien ir izpildīti.

Tīmekļa un mobilā lietotne izmanto vienu API. Lai to pārbaudītu, pievienojiet ieradumu tīmekļa lietotnē un atjaunojiet sarakstu mobilajā lietotnē. Pēc tam pievienojiet ieradumu mobilajā lietotnē un tīmekļa lietotnē nospiediet **Atjaunot**.

