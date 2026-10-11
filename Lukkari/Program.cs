using Ical.Net;
using System.Text;

// Laita tähän oma iCal-linkkisi.
// Älä julkaise linkkiä esimerkiksi GitHubissa.
string calendarUrl =
    "https://lukkarikone.karelia.fi/ical.php?hash=YOUR_PRIVATE_HASH";

using HttpClient client = new HttpClient();

try
{
    Console.OutputEncoding = Encoding.UTF8;

    Console.WriteLine("Haetaan lukujärjestystä...");
    Console.WriteLine();

    byte[] data = await client.GetByteArrayAsync(calendarUrl);
    string ics = Encoding.UTF8.GetString(data);

    var calendar = Calendar.Load(ics);

    if (calendar == null)
    {
        Console.WriteLine("Kalenteria ei voitu lukea.");
        return;
    }

    TimeZoneInfo finnishTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");

    DateTime today = DateTime.Today;

    var todaysEvents = calendar.Events
        .Select(tapahtuma => new
        {
            Event = tapahtuma,

            Start = TimeZoneInfo.ConvertTimeFromUtc(
                tapahtuma.DtStart.AsUtc,
                finnishTimeZone),

            End = TimeZoneInfo.ConvertTimeFromUtc(
                tapahtuma.DtEnd.AsUtc,
                finnishTimeZone)
        })
        .Where(tapahtuma => tapahtuma.Start.Date == today)
        .OrderBy(tapahtuma => tapahtuma.Start)
        .ToList();

    Console.WriteLine($"LUKUJÄRJESTYS {today:dd.MM.yyyy}");
    Console.WriteLine("--------------------------------");

    if (todaysEvents.Count == 0)
    {
        Console.WriteLine("Tänään ei ole tapahtumia.");
    }
    else
    {
        foreach (var tapahtuma in todaysEvents)
        {
            Console.WriteLine();
            Console.WriteLine(
                $"{tapahtuma.Start:HH:mm} - {tapahtuma.End:HH:mm}");

            Console.WriteLine(tapahtuma.Event.Summary);

            if (!string.IsNullOrWhiteSpace(tapahtuma.Event.Location))
            {
                Console.WriteLine(
                    $"Paikka: {tapahtuma.Event.Location}");
            }

            if (!string.IsNullOrWhiteSpace(tapahtuma.Event.Description))
            {
                Console.WriteLine(tapahtuma.Event.Description);
            }

            Console.WriteLine("--------------------------------");
        }
    }
}
catch (HttpRequestException ex)
{
    Console.WriteLine("Lukujärjestyksen lataaminen epäonnistui:");
    Console.WriteLine(ex.Message);
}
catch (Exception ex)
{
    Console.WriteLine("Ohjelmassa tapahtui virhe:");
    Console.WriteLine(ex.Message);
}

Console.WriteLine();
Console.WriteLine("Paina Enter lopettaaksesi.");
Console.ReadLine();
