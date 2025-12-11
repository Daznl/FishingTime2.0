using Svg;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WeatherGUI
{
    public class BOMfunctions
    {
        private Dictionary<string, Dictionary<DateTime, DayInfo>> bomLocationForecasts;

        private string? lastRegionClicked = null;
        private int currentDayIndex = 0;

        private SvgRegionLoader.Renderer? _svgRenderer;

        private readonly TextBox _regionForecast;
        private readonly TextBox _regionName;
        private readonly TextBox _maxWind;
        private readonly TextBox _maxSeas;
        private readonly TextBox _maxSwell;

        private readonly string assetsPath;
        private readonly string svgPath;
        private readonly string mapPath;

        private bool textDebugDumpEnabled = false;

        public sealed class Thresholds
        {
            public bool WindEnabled { get; init; }
            public bool SeasEnabled { get; init; }
            public bool SwellEnabled { get; init; }
            public double MaxWind { get; init; }
            public double MaxSeas { get; init; }
            public double MaxSwell { get; init; }
        }

        public BOMfunctions(TextBox regionForecast, 
                            TextBox regionName,
                            TextBox maxWind, 
                            TextBox maxSeas, 
                            TextBox maxSwell)
        {
            _regionForecast = regionForecast;
            _regionName = regionName;
            _maxWind = maxWind;
            _maxSeas = maxSeas;
            _maxSwell = maxSwell;

            assetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            svgPath = Path.Combine(assetsPath, "BOMRegions.svg");
            mapPath = Path.Combine(assetsPath, "RegionMap.json");
        }

        public void Dispose()
        {
            _svgRenderer?.Dispose();
            _svgRenderer = null;
        }

        private Thresholds GetThresholds()
        {
            bool windParsed = double.TryParse(_maxWind.Text, out double maxWind);
            bool seasParsed = double.TryParse(_maxSeas.Text, out double maxSeas);
            bool swellParsed = double.TryParse(_maxSwell.Text, out double maxSwell);

            return new Thresholds
            {
                WindEnabled = windParsed,
                SeasEnabled = seasParsed,
                SwellEnabled = swellParsed,
                MaxWind = maxWind,
                MaxSeas = maxSeas,
                MaxSwell = maxSwell
            };
        }

        public async Task DisplayBomRegionsAsync(Panel hostPanel)
        {
            try
            {
                // 1) Ensure BOM locations are loaded
                if (bomLocationForecasts == null || bomLocationForecasts.Count == 0)
                {
                    await LoadBomLocations();
                }

                // 2) Validate file paths BEFORE attaching
                ValidateFilePaths();

                // 3) (Re)attach SVG
                AttachSVG(hostPanel);

                // 4) Region click -> details
                _svgRenderer.RegionClicked += (bomName, region) =>{ShowRegionDetails(bomName);};

                if (textDebugDumpEnabled)
                {
                    TextDebugDump();
                }

                // 5) Initial repaint
                hostPanel.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to display SVG:\n" + ex,
                    "SVG Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ValidateFilePaths()
        {
            if (!File.Exists(svgPath))
            {
                MessageBox.Show($"SVG file not found:\n{svgPath}",
                    "SVG Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (mapPath != null && !File.Exists(mapPath))
            {
                // Non-fatal: we can still show the SVG without a region map
                MessageBox.Show(
                    $"Region map JSON not found:\n{mapPath}\n\nContinuing with an empty mapping.",
                    "Region Map Warning",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        public async Task LoadBomLocations()
        {
            try
            {
                var fetcher = new WeatherDataFetcher();
                string xmlData = await fetcher.FetchXMLData();

                if (string.IsNullOrEmpty(xmlData))
                {
                    MessageBox.Show("Failed to fetch BOM data.",
                        "BOM Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var extractor = new DataExtraction();
                bomLocationForecasts = extractor.XMLExtractionAllAreas(xmlData);

                if (bomLocationForecasts == null || bomLocationForecasts.Count == 0)
                {
                    MessageBox.Show("No BOM locations were parsed from the data.",
                        "BOM Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var stringFunctions = new StringFunctions();

                var t = GetThresholds();
                stringFunctions.PrecomputeFishingConditions(t, bomLocationForecasts);
            }
            catch (Exception ex)
            {
                // Let the caller know something went wrong
                MessageBox.Show("Error loading BOM locations:\n" + ex,
                    "BOM Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw; // optional: rethrow if you want DisplayBomRegionsAsync to also handle it
            }
        }

        public void AttachSVG(Panel hostPanel)
        {
            _svgRenderer?.Dispose();

            Dictionary<string, string> svgToBom;
            try
            {
                if (mapPath != null && File.Exists(mapPath))
                {
                    var json = File.ReadAllText(mapPath);
                    svgToBom = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(
                                   json,
                                   new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                               ) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    svgToBom = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
            }
            catch (Exception jsonEx)
            {
                MessageBox.Show("Error reading RegionMap.json:\n" + jsonEx.Message,
                    "JSON Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                _svgRenderer = SvgRegionLoader.Attach(hostPanel, svgPath, svgToBom, this);
            }
            catch (Exception attachEx)
            {
                MessageBox.Show("Error attaching SVG renderer:\n" + attachEx,
                    "SVG Attach Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        public void ShowRegionDetails(string selectedLocation)
        {
            if (string.IsNullOrEmpty(selectedLocation) || bomLocationForecasts == null)
            {
                _regionForecast.Text = "Please load BOM locations first.";
                return;
            }

            string? dictKey = FindBomKey(selectedLocation);
            if (dictKey == null)
            {
                _regionForecast.Text = $"No data for {selectedLocation}";
                return;
            }

            lastRegionClicked = dictKey; // remember the region

            var forecastData = bomLocationForecasts[dictKey];
            var orderedDates = forecastData.Keys.OrderBy(d => d).ToList();
            if (orderedDates.Count == 0) return;

            // Clamp index to valid range
            currentDayIndex = Math.Max(0, Math.Min(currentDayIndex, orderedDates.Count - 1));

            var date = orderedDates[currentDayIndex];
            var dayInfo = forecastData[date];

            // local helper: pull a section out of the Weather blob
            static string ExtractSection(string headerRegex, string source)
            {
                if (string.IsNullOrWhiteSpace(source)) return "";
                var re = new Regex(
                    $@"(?is)\b{headerRegex}\s*:\s*(.*?)(?=\b(?:winds?|seas?|swell|weather)\s*:|\Z)",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline);
                var m = re.Match(source);
                return m.Success ? m.Groups[1].Value.Trim() : "";
            }

            // Use explicit fields if present; otherwise parse from the Weather blob
            string winds = !string.IsNullOrWhiteSpace(dayInfo.Wind) ? dayInfo.Wind : ExtractSection("winds?", dayInfo.Weather);
            string seas = !string.IsNullOrWhiteSpace(dayInfo.Tides) ? dayInfo.Tides : ExtractSection("seas?", dayInfo.Weather);
            string swell = !string.IsNullOrWhiteSpace(dayInfo.Swell) ? dayInfo.Swell : ExtractSection("swell", dayInfo.Weather);
            string weatherTextOnly =
                // If the Weather blob actually contains subheaders (Winds/Seas/Swell/Weather),
                // extract just the Weather paragraph; otherwise use the raw Weather string.
                ExtractSection("weather", dayInfo.Weather);
            if (string.IsNullOrWhiteSpace(weatherTextOnly))
                weatherTextOnly = dayInfo.Weather?.Trim() ?? "";

            var sb = new StringBuilder();
            sb.AppendLine($"Date: {date:dddd, dd/MM/yyyy}");
            if (!string.IsNullOrWhiteSpace(winds)) sb.AppendLine($"Winds: {winds}");
            if (!string.IsNullOrWhiteSpace(seas)) sb.AppendLine($"Seas: {seas}");
            if (!string.IsNullOrWhiteSpace(swell)) sb.AppendLine($"Swell: {swell}");
            if (!string.IsNullOrWhiteSpace(weatherTextOnly)) sb.AppendLine($"Weather: {weatherTextOnly}");

            _regionForecast.Text = sb.ToString();

            // optional label just for date
            _regionName.Text = date.ToString("dddd, dd/MM/yyyy");
        }

        public void NextDay()
        {
            if (lastRegionClicked == null) return;
            if (currentDayIndex < 2) // don’t go past 2
            {
                currentDayIndex++;
                ShowRegionDetails(lastRegionClicked);
                _svgRenderer?.RequestRepaint();
            }
        }

        public void PreviousDay()
        {
            if (lastRegionClicked == null) return;
            if (currentDayIndex > 0)
            {
                currentDayIndex--;
                ShowRegionDetails(lastRegionClicked);
                _svgRenderer?.RequestRepaint();
            }
        }

        private void TextDebugDump()
        {
            if (bomLocationForecasts != null && bomLocationForecasts.Count > 0)
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "BOM_Regions.txt");

                var lines = bomLocationForecasts.Keys.OrderBy(k => k);
                File.WriteAllLines(path, lines);
            }

            if (_svgRenderer.Regions?.Count > 0)
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "SVG_Regions.txt");

                var lines = _svgRenderer.Regions
                    .Select(r => $"ID: {r.Id} | Name: {r.Name}")
                    .OrderBy(s => s);

                File.WriteAllLines(path, lines);
            }
        }

        public bool IsRegionGoodForFishing(string regionName)
        {
            if (bomLocationForecasts == null) return true;

            string? key = FindBomKey(regionName);
            if (key == null) return true;

            var forecastData = bomLocationForecasts[key];
            var orderedDates = forecastData.Keys.OrderBy(d => d).ToList();
            if (orderedDates.Count == 0) return true;

            int idx = Math.Max(0, Math.Min(currentDayIndex, orderedDates.Count - 1));
            var date = orderedDates[idx];
            return forecastData[date].IsGoodForFishing;
        }

        public void RecomputeFishingConditionsAndRepaint()
        {
            
            var t = GetThresholds();
            var stringFunctions = new StringFunctions();
            stringFunctions.PrecomputeFishingConditions(t, bomLocationForecasts);
            _svgRenderer?.RequestRepaint();
        }

        private string? FindBomKey(string clickedName)
        {
            if (bomLocationForecasts == null || bomLocationForecasts.Count == 0) return null;

            string normClicked = NormalizeKey(clickedName);

            // 1) exact (fast)
            if (bomLocationForecasts.ContainsKey(clickedName)) return clickedName;

            // 2) normalized equality (case-insensitive)
            var exactNorm = bomLocationForecasts.Keys
                .FirstOrDefault(k => string.Equals(NormalizeKey(k), normClicked, StringComparison.OrdinalIgnoreCase));
            if (exactNorm != null) return exactNorm;

            // 3) prefix match on the text before the colon (safety)
            string clickedPrefix = normClicked.Split(':')[0];
            var prefix = bomLocationForecasts.Keys.FirstOrDefault(
                k => string.Equals(NormalizeKey(k).Split(':')[0], clickedPrefix, StringComparison.OrdinalIgnoreCase));

            return prefix;
        }

        private static string NormalizeKey(string s)
        {
            if (s == null) return "";

            // normalize unicode → ASCII-ish
            s = s.Trim();
            s = s.Replace('\u2013', '-')  // en dash
                 .Replace('\u2014', '-')  // em dash
                 .Replace('\u00A0', ' '); // non-breaking space

            // collapse whitespace
            s = Regex.Replace(s, @"\s+", " ");

            // normalize " : " spacing
            s = Regex.Replace(s, @"\s*:\s*", ": ");

            return s;
        }
    }
}
