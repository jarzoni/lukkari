using Ical.Net.CalendarComponents;
using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using IcalCalendar = Ical.Net.Calendar;

namespace LukkariUI
{
    public partial class MainWindow : Window
    {
        // ============================================================
        // ASETUKSET
        // ============================================================

        // Laita tähän OMA UUSI iCal-linkkisi.
        // Älä julkaise hashia GitHubissa.
        private const string CalendarUrl =
            "https://lukkarikone.karelia.fi/ical.php?hash=YOUR_PRIVATE_HASH";

        private IcalCalendar? _calendar;

        // Näytettävän viikon maanantai
        private DateTime _weekStart;

        private readonly CultureInfo _finnishCulture =
            new CultureInfo("fi-FI");

        private readonly TimeZoneInfo _finnishTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");

        // Kalenterin näkyvä aika
        private const int StartHour = 8;
        private const int EndHour = 21;

        // Yksi rivi = 15 minuuttia
        private const double RowHeight = 20;

        private bool IsDarkMode =>
            DarkModeCheckBox.IsChecked == true;


        // ============================================================
        // KÄYNNISTYS
        // ============================================================

        public MainWindow()
        {
            InitializeComponent();

            _weekStart = GetMonday(DateTime.Today);

            Loaded += MainWindow_Loaded;
        }


        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            ApplyTheme();

            await LoadCalendarAsync();

            RenderWeek();
        }


        // ============================================================
        // ICAL-KALENTERIN LATAAMINEN
        // ============================================================

        private async Task LoadCalendarAsync()
        {
            try
            {
                using HttpClient client = new HttpClient();

                byte[] data =
                    await client.GetByteArrayAsync(CalendarUrl);

                string ics =
                    Encoding.UTF8.GetString(data);

                _calendar =
                    IcalCalendar.Load(ics);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Lukujärjestyksen lataaminen epäonnistui.\n\n" +
                    ex.Message,
                    "Virhe",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        // ============================================================
        // VIIKON PIIRTÄMINEN
        // ============================================================

        private void RenderWeek()
        {
            if (_calendar == null)
                return;

            UpdateWeekHeaders();

            BuildScheduleGrid();
        }


        private void UpdateWeekHeaders()
        {
            DateTime friday =
                _weekStart.AddDays(4);

            int weekNumber =
                ISOWeek.GetWeekOfYear(_weekStart);

            WeekTitle.Text =
                $"Viikko {weekNumber}   •   " +
                $"{_weekStart:dd.MM.} – {friday:dd.MM.yyyy}";

            MondayHeader.Text =
                GetDayHeader(_weekStart);

            TuesdayHeader.Text =
                GetDayHeader(_weekStart.AddDays(1));

            WednesdayHeader.Text =
                GetDayHeader(_weekStart.AddDays(2));

            ThursdayHeader.Text =
                GetDayHeader(_weekStart.AddDays(3));

            FridayHeader.Text =
                GetDayHeader(_weekStart.AddDays(4));
        }


        private string GetDayHeader(DateTime date)
        {
            string[] dayNames =
            {
                "",
                "ma",
                "ti",
                "ke",
                "to",
                "pe",
                "la"
            };

            int index =
                date.DayOfWeek == DayOfWeek.Sunday
                    ? 0
                    : (int)date.DayOfWeek;

            string day =
                index >= 1 && index <= 6
                    ? dayNames[index]
                    : "su";

            return $"{day} {date:dd.MM.}";
        }


        // ============================================================
        // KALENTERIRUUDUKKO
        // ============================================================

        private void BuildScheduleGrid()
        {
            ScheduleGrid.Children.Clear();
            ScheduleGrid.RowDefinitions.Clear();
            ScheduleGrid.ColumnDefinitions.Clear();

            // Kellonaikasarake
            ScheduleGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = new GridLength(75)
                });

            // Ma–Pe
            for (int i = 0; i < 5; i++)
            {
                ScheduleGrid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width = new GridLength(
                            1,
                            GridUnitType.Star)
                    });
            }

            int totalRows =
                (EndHour - StartHour) * 4;

            // 15 minuutin rivit
            for (int i = 0; i < totalRows; i++)
            {
                ScheduleGrid.RowDefinitions.Add(
                    new RowDefinition
                    {
                        Height = new GridLength(RowHeight)
                    });
            }

            DrawTodayHighlight(totalRows);

            DrawGridLines(totalRows);

            DrawTimeLabels();

            DrawEvents();

            DrawCurrentTimeLine();
        }


        // ============================================================
        // TÄMÄN PÄIVÄN KOROSTUS
        // ============================================================

        private void DrawTodayHighlight(int totalRows)
        {
            DateTime today =
                DateTime.Today;

            int dayIndex =
                (today - _weekStart).Days;

            // Jos katsotaan jotain muuta viikkoa
            if (dayIndex < 0 || dayIndex > 4)
                return;

            Color highlightColor =
                IsDarkMode
                    ? Color.FromArgb(35, 120, 160, 255)
                    : Color.FromArgb(25, 255, 220, 100);

            Border background =
                new Border
                {
                    Background =
                        new SolidColorBrush(highlightColor)
                };

            Grid.SetColumn(
                background,
                dayIndex + 1);

            Grid.SetRow(
                background,
                0);

            Grid.SetRowSpan(
                background,
                totalRows);

            Panel.SetZIndex(
                background,
                -20);

            ScheduleGrid.Children.Add(
                background);
        }


        // ============================================================
        // RUUDUKON VIIVAT
        // ============================================================

        private void DrawGridLines(int totalRows)
        {
            Brush smallLine =
                IsDarkMode
                    ? new SolidColorBrush(
                        Color.FromRgb(50, 50, 55))
                    : new SolidColorBrush(
                        Color.FromRgb(230, 230, 230));

            Brush hourLine =
                IsDarkMode
                    ? new SolidColorBrush(
                        Color.FromRgb(75, 75, 80))
                    : new SolidColorBrush(
                        Color.FromRgb(195, 195, 195));

            // Vaakaviivat
            for (int row = 0;
                 row < totalRows;
                 row++)
            {
                Border line =
                    new Border
                    {
                        BorderThickness =
                            new Thickness(
                                0,
                                row % 4 == 0 ? 1 : 0.5,
                                0,
                                0),

                        BorderBrush =
                            row % 4 == 0
                                ? hourLine
                                : smallLine
                    };

                Grid.SetRow(
                    line,
                    row);

                Grid.SetColumn(
                    line,
                    1);

                Grid.SetColumnSpan(
                    line,
                    5);

                Panel.SetZIndex(
                    line,
                    -10);

                ScheduleGrid.Children.Add(
                    line);
            }

            // Pystyviivat
            for (int column = 1;
                 column <= 5;
                 column++)
            {
                Border separator =
                    new Border
                    {
                        BorderThickness =
                            new Thickness(
                                1,
                                0,
                                0,
                                0),

                        BorderBrush =
                            smallLine
                    };

                Grid.SetColumn(
                    separator,
                    column);

                Grid.SetRow(
                    separator,
                    0);

                Grid.SetRowSpan(
                    separator,
                    totalRows);

                Panel.SetZIndex(
                    separator,
                    -10);

                ScheduleGrid.Children.Add(
                    separator);
            }
        }


        // ============================================================
        // KELLONAJAT
        // ============================================================

        private void DrawTimeLabels()
        {
            for (int hour = StartHour;
                 hour <= EndHour;
                 hour++)
            {
                int row =
                    (hour - StartHour) * 4;

                if (row >=
                    ScheduleGrid.RowDefinitions.Count)
                    break;

                TextBlock label =
                    new TextBlock
                    {
                        Text = $"{hour:00}:00",

                        FontSize = 13,

                        HorizontalAlignment =
                            HorizontalAlignment.Right,

                        VerticalAlignment =
                            VerticalAlignment.Top,

                        Margin =
                            new Thickness(
                                0,
                                -8,
                                10,
                                0)
                    };

                Grid.SetColumn(
                    label,
                    0);

                Grid.SetRow(
                    label,
                    row);

                ScheduleGrid.Children.Add(
                    label);
            }
        }


        // ============================================================
        // TAPAHTUMIEN PIIRTÄMINEN
        // ============================================================

        private void DrawEvents()
        {
            if (_calendar == null)
                return;

            foreach (CalendarEvent calendarEvent
                     in _calendar.Events)
            {
                if (calendarEvent.DtStart == null ||
                    calendarEvent.DtEnd == null)
                    continue;

                DateTime start =
                    TimeZoneInfo.ConvertTimeFromUtc(
                        calendarEvent.DtStart.AsUtc,
                        _finnishTimeZone);

                DateTime end =
                    TimeZoneInfo.ConvertTimeFromUtc(
                        calendarEvent.DtEnd.AsUtc,
                        _finnishTimeZone);

                // Ei kuulu näkyvälle viikolle
                if (start.Date < _weekStart ||
                    start.Date > _weekStart.AddDays(4))
                    continue;

                int dayIndex =
                    (start.Date -
                     _weekStart.Date).Days;

                if (dayIndex < 0 ||
                    dayIndex > 4)
                    continue;

                int startMinutes =
                    (start.Hour - StartHour) * 60
                    + start.Minute;

                int endMinutes =
                    (end.Hour - StartHour) * 60
                    + end.Minute;

                int maximumMinutes =
                    (EndHour - StartHour) * 60;

                // Kokonaan näkymän ulkopuolella
                if (endMinutes <= 0 ||
                    startMinutes >= maximumMinutes)
                    continue;

                startMinutes =
                    Math.Max(
                        0,
                        startMinutes);

                endMinutes =
                    Math.Min(
                        maximumMinutes,
                        endMinutes);

                int startRow =
                    startMinutes / 15;

                int durationMinutes =
                    endMinutes - startMinutes;

                int rowSpan =
                    Math.Max(
                        1,
                        (int)Math.Ceiling(
                            durationMinutes / 15.0));

                Border eventCard =
                    CreateEventCard(
                        calendarEvent,
                        start,
                        end);

                Grid.SetColumn(
                    eventCard,
                    dayIndex + 1);

                Grid.SetRow(
                    eventCard,
                    startRow);

                Grid.SetRowSpan(
                    eventCard,
                    rowSpan);

                Panel.SetZIndex(
                    eventCard,
                    5);

                ScheduleGrid.Children.Add(
                    eventCard);
            }
        }


        // ============================================================
        // TAPAHTUMAKORTTI
        // ============================================================

        private Border CreateEventCard(
            CalendarEvent calendarEvent,
            DateTime start,
            DateTime end)
        {
            StackPanel content =
                new StackPanel();

            TextBlock timeText =
                new TextBlock
                {
                    Text =
                        $"{start:HH:mm} – {end:HH:mm}",

                    FontSize = 11,

                    FontWeight =
                        FontWeights.SemiBold
                };

            TextBlock summary =
                new TextBlock
                {
                    Text =
                        calendarEvent.Summary
                        ?? "Tapahtuma",

                    FontSize = 13,

                    FontWeight =
                        FontWeights.SemiBold,

                    TextWrapping =
                        TextWrapping.Wrap,

                    Margin =
                        new Thickness(
                            0,
                            3,
                            0,
                            0)
                };

            content.Children.Add(
                timeText);

            content.Children.Add(
                summary);

            if (!string.IsNullOrWhiteSpace(
                    calendarEvent.Location))
            {
                TextBlock location =
                    new TextBlock
                    {
                        Text =
                            calendarEvent.Location,

                        FontSize = 11,

                        TextWrapping =
                            TextWrapping.Wrap,

                        Margin =
                            new Thickness(
                                0,
                                4,
                                0,
                                0)
                    };

                content.Children.Add(
                    location);
            }

            Border card =
                new Border
                {
                    Background =
                        GetEventBrush(
                            calendarEvent.Summary
                            ?? ""),

                    BorderBrush =
                        IsDarkMode
                            ? new SolidColorBrush(
                                Color.FromRgb(
                                    95,
                                    95,
                                    105))
                            : new SolidColorBrush(
                                Color.FromRgb(
                                    220,
                                    220,
                                    225)),

                    BorderThickness =
                        new Thickness(1),

                    CornerRadius =
                        new CornerRadius(6),

                    Padding =
                        new Thickness(7),

                    Margin =
                        new Thickness(
                            3,
                            2,
                            3,
                            2),

                    Child = content,

                    Cursor =
                        Cursors.Hand
                };

            card.ToolTip =
                "Klikkaa nähdäksesi lisätiedot";

            card.MouseLeftButtonUp +=
                (sender, args) =>
                {
                    ShowEventDetails(
                        calendarEvent,
                        start,
                        end);
                };

            return card;
        }


        // ============================================================
        // TAPAHTUMAN LISÄTIEDOT
        // ============================================================

        private void ShowEventDetails(
            CalendarEvent calendarEvent,
            DateTime start,
            DateTime end)
        {
            StringBuilder details =
                new StringBuilder();

            details.AppendLine(
                calendarEvent.Summary
                ?? "Tapahtuma");

            details.AppendLine();

            details.AppendLine(
                $"Aika: {start:dd.MM.yyyy HH:mm} – {end:HH:mm}");

            if (!string.IsNullOrWhiteSpace(
                    calendarEvent.Location))
            {
                details.AppendLine(
                    $"Paikka: {calendarEvent.Location}");
            }

            if (!string.IsNullOrWhiteSpace(
                    calendarEvent.Description))
            {
                details.AppendLine();

                string description =
                    calendarEvent.Description
                        .Replace("\\n", "\n")
                        .Replace("\\,", ",");

                details.AppendLine(
                    description);
            }

            MessageBox.Show(
                details.ToString(),
                "Tapahtuman tiedot",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }


        // ============================================================
        // TAPAHTUMIEN VÄRIT
        // ============================================================

        private Brush GetEventBrush(string text)
        {
            // Ruokailu omalla värillä
            if (text.Contains(
                    "Ruokailu",
                    StringComparison.OrdinalIgnoreCase) ||
                text.Contains(
                    "Lunch",
                    StringComparison.OrdinalIgnoreCase))
            {
                return new SolidColorBrush(
                    IsDarkMode
                        ? Color.FromRgb(
                            32,
                            105,
                            92)
                        : Color.FromRgb(
                            123,
                            216,
                            197));
            }

            string eventKey =
                GetEventColorKey(text);

            int hash =
                GetStableHash(eventKey);

            string[] lightColors =
            {
                "#B9BAF4",
                "#E76191",
                "#B35DFC",
                "#F4B5B1",
                "#69B2EB",
                "#F7C97A",
                "#9ED69E",
                "#C2A5E9"
            };

            string[] darkColors =
            {
                "#41436A",
                "#773852",
                "#573C74",
                "#744743",
                "#315E80",
                "#755E31",
                "#3E6842",
                "#594472"
            };

            string[] palette =
                IsDarkMode
                    ? darkColors
                    : lightColors;

            string color =
                palette[
                    Math.Abs(hash)
                    % palette.Length];

            return new SolidColorBrush(
                (Color)
                ColorConverter.ConvertFromString(
                    color));
        }


        private string GetEventColorKey(
            string text)
        {
            // Etsitään esimerkiksi DT10002-3005.
            Match match =
                Regex.Match(
                    text,
                    @"DT\d+-\d+",
                    RegexOptions.IgnoreCase);

            if (match.Success)
                return match.Value.ToUpperInvariant();

            return text;
        }


        private int GetStableHash(
            string text)
        {
            unchecked
            {
                int hash = 23;

                foreach (char character in text)
                {
                    hash =
                        hash * 31
                        + character;
                }

                return hash;
            }
        }


        // ============================================================
        // NYKYHETKEN PUNAINEN VIIVA
        // ============================================================

        private void DrawCurrentTimeLine()
        {
            DateTime now =
                DateTime.Now;

            // Punainen viiva vain tämän viikon kohdalle
            if (now.Date < _weekStart ||
                now.Date > _weekStart.AddDays(4))
                return;

            int dayIndex =
                (now.Date -
                 _weekStart).Days;

            if (dayIndex < 0 ||
                dayIndex > 4)
                return;

            if (now.Hour < StartHour ||
                now.Hour >= EndHour)
                return;

            int minutes =
                (now.Hour - StartHour) * 60
                + now.Minute;

            int row =
                minutes / 15;

            double offset =
                (minutes % 15)
                / 15.0
                * RowHeight;

            Border line =
                new Border
                {
                    Height = 2,

                    Background =
                        Brushes.Red,

                    VerticalAlignment =
                        VerticalAlignment.Top,

                    Margin =
                        new Thickness(
                            0,
                            offset,
                            0,
                            0)
                };

            Grid.SetColumn(
                line,
                dayIndex + 1);

            Grid.SetRow(
                line,
                row);

            Panel.SetZIndex(
                line,
                20);

            ScheduleGrid.Children.Add(
                line);
        }


        // ============================================================
        // NAVIGAATIO
        // ============================================================

        private void PreviousWeek_Click(
            object sender,
            RoutedEventArgs e)
        {
            _weekStart =
                _weekStart.AddDays(-7);

            RenderWeek();
        }


        private void NextWeek_Click(
            object sender,
            RoutedEventArgs e)
        {
            _weekStart =
                _weekStart.AddDays(7);

            RenderWeek();
        }


        private void Today_Click(
            object sender,
            RoutedEventArgs e)
        {
            _weekStart =
                GetMonday(DateTime.Today);

            RenderWeek();
        }


        private async void Refresh_Click(
            object sender,
            RoutedEventArgs e)
        {
            await LoadCalendarAsync();

            RenderWeek();
        }


        // ============================================================
        // DARK MODE
        // ============================================================

        private void DarkMode_Changed(
            object sender,
            RoutedEventArgs e)
        {
            // XAML voi laukaista tämän jo InitializeComponentin aikana.
            if (!IsLoaded)
                return;

            ApplyTheme();

            RenderWeek();
        }


        private void ApplyTheme()
        {
            Brush background;
            Brush topBarBackground;
            Brush headerBackground;
            Brush foreground;
            Brush border;

            if (IsDarkMode)
            {
                background =
                    new SolidColorBrush(
                        Color.FromRgb(
                            24,
                            24,
                            28));

                topBarBackground =
                    new SolidColorBrush(
                        Color.FromRgb(
                            31,
                            31,
                            36));

                headerBackground =
                    new SolidColorBrush(
                        Color.FromRgb(
                            28,
                            28,
                            33));

                foreground =
                    new SolidColorBrush(
                        Color.FromRgb(
                            238,
                            238,
                            242));

                border =
                    new SolidColorBrush(
                        Color.FromRgb(
                            60,
                            60,
                            68));
            }
            else
            {
                background =
                    Brushes.White;

                topBarBackground =
                    new SolidColorBrush(
                        Color.FromRgb(
                            250,
                            250,
                            250));

                headerBackground =
                    Brushes.White;

                foreground =
                    new SolidColorBrush(
                        Color.FromRgb(
                            25,
                            25,
                            25));

                border =
                    new SolidColorBrush(
                        Color.FromRgb(
                            220,
                            220,
                            220));
            }

            RootGrid.Background =
                background;

            Background =
                background;

            Foreground =
                foreground;

            TopBar.Background =
                topBarBackground;

            TopBar.BorderBrush =
                border;

            DayHeaderGrid.Background =
                headerBackground;

            // Päiväotsikoiden reunat
            foreach (Border headerBorder
                     in DayHeaderGrid.Children
                         .OfType<Border>())
            {
                headerBorder.BorderBrush =
                    border;
            }

            ApplyThemeToControls(
                RootGrid,
                foreground,
                border);
        }


        private void ApplyThemeToControls(
            DependencyObject parent,
            Brush foreground,
            Brush border)
        {
            foreach (object childObject
                     in LogicalTreeHelper.GetChildren(parent))
            {
                if (childObject
                    is not DependencyObject child)
                    continue;

                if (child is Button button)
                {
                    button.Foreground =
                        IsDarkMode
                            ? Brushes.White
                            : Brushes.Black;

                    button.Background =
                        IsDarkMode
                            ? new SolidColorBrush(
                                Color.FromRgb(
                                    50,
                                    50,
                                    57))
                            : new SolidColorBrush(
                                Color.FromRgb(
                                    245,
                                    245,
                                    245));

                    button.BorderBrush =
                        border;
                }

                if (child is CheckBox checkBox)
                {
                    checkBox.Foreground =
                        foreground;
                }

                ApplyThemeToControls(
                    child,
                    foreground,
                    border);
            }
        }


        // ============================================================
        // APUFUNKTIOT
        // ============================================================

        private DateTime GetMonday(
            DateTime date)
        {
            int difference =
                ((int)date.DayOfWeek + 6)
                % 7;

            return date.Date.AddDays(
                -difference);
        }
    }
}
