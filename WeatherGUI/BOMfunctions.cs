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

        private sealed class Thresholds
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

        //public async Task DisplayBomRegionsAsync(Panel hostPanel, string svgPath, string? mapPath = null)
        //{
        //    try
        //    {
        //        // Ensure BOM locations are loaded
        //        if (bomLocationForecasts == null || bomLocationForecasts.Count == 0)
        //        {
        //            await LoadBomLocations();

        //            // Save BOM region names to file
        //            if (bomLocationForecasts != null && bomLocationForecasts.Count > 0)
        //            {
        //                string path = Path.Combine(
        //                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
        //                    "BOM_Regions.txt");

        //                var lines = bomLocationForecasts.Keys.OrderBy(k => k);
        //                File.WriteAllLines(path, lines);
        //            }
        //        }

        //        // (Re)attach SVG
        //        _svgRenderer?.Dispose();

        //        var svgToBom =
        //            (mapPath != null && File.Exists(mapPath))
        //                ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(
        //                      File.ReadAllText(mapPath),
        //                      new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        //                  ) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        //                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        //        _svgRenderer = SvgRegionLoader.Attach(hostPanel, svgPath, svgToBom, this);

        //        // Region click -> details
        //        _svgRenderer.RegionClicked += (bomName, region) =>
        //        {
        //            ShowRegionDetails(bomName);
        //        };

        //        // Dump SVG regions to Desktop (optional)
        //        if (_svgRenderer.Regions?.Count > 0)
        //        {
        //            string path = Path.Combine(
        //                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
        //                "SVG_Regions.txt");

        //            var lines = _svgRenderer.Regions
        //                .Select(r => $"ID: {r.Id} | Name: {r.Name}")
        //                .OrderBy(s => s);

        //            File.WriteAllLines(path, lines);
        //        }

        //        hostPanel.Invalidate();
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show("Failed to display SVG:\n" + ex, "SVG Error",
        //            MessageBoxButtons.OK, MessageBoxIcon.Error);
        //    }
        //}

        public async Task DisplayBomRegionsAsync(Panel hostPanel, string svgPath, string? mapPath = null)
        {
            try
            {
                // 1) Ensure BOM locations are loaded
                if (bomLocationForecasts == null || bomLocationForecasts.Count == 0)
                {
                    await LoadBomLocations();

                    // Optional: dump region names to Desktop
                    if (bomLocationForecasts != null && bomLocationForecasts.Count > 0)
                    {
                        string path = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                            "BOM_Regions.txt");

                        var lines = bomLocationForecasts.Keys.OrderBy(k => k);
                        File.WriteAllLines(path, lines);
                    }
                }

                // 2) Validate file paths BEFORE attaching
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

                // 3) (Re)attach SVG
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

                // 4) Region click -> details
                _svgRenderer.RegionClicked += (bomName, region) =>
                {
                    ShowRegionDetails(bomName);
                };

                // 5) Optional: dump SVG regions to Desktop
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

                hostPanel.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to display SVG:\n" + ex,
                    "SVG Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

                PrecomputeFishingConditions();
            }
            catch (Exception ex)
            {
                // Let the caller know something went wrong
                MessageBox.Show("Error loading BOM locations:\n" + ex,
                    "BOM Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw; // optional: rethrow if you want DisplayBomRegionsAsync to also handle it
            }
        }

        //Reads the Text and extracts the maximum values for Wind, Seas and Swell
        public (double? maxWind, double? maxSeas, double? maxSwell) ExtractExtrema(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return (null, null, null);

            // Normalize punctuation
            string norm = text
                .Replace('\u2013', '-')   // remove medium dash
                .Replace('\u2014', '-')   // remove long dash
                .Replace('\u00A0', ' ')   // remove line break space
                .Trim();                  // remove start or end spaces

            var (_, windMax) = ExtractExtremaFromSection(norm, "winds?");
            var (_, seasMax) = ExtractExtremaFromSection(norm, "seas?");
            var (_, swellMax) = ExtractExtremaFromSection(norm, "swell");

            return (windMax, seasMax, swellMax);
        }

        //Finds Min and Max values from a specific section in the text
        //Tested with bulk logs from BOM forecasts (Works very well)
        private static (double? min, double? max) ExtractExtremaFromSection(string text, string sectionKeywordRegex)
        {
            // Match the header anywhere; capture lazily until next header or end
            var sectionPattern = new Regex(
                $@"(?is)\b{sectionKeywordRegex}\s*:\s*(.*?)(?=\b(?:winds?|seas?|swell|weather)\s*:|\Z)",
                RegexOptions.Singleline | RegexOptions.IgnoreCase);

            var m = sectionPattern.Match(text);
            if (!m.Success) return (null, null);

            string content = m.Groups[1].Value;

            // IMPORTANT: do NOT rewrite "up to X" to "0 to X" (no artificial zeros)
            // Keep a light normalization for "about/around ~1.2" → "1.2"
            content = Regex.Replace(content, @"\b(around|about|approx(?:\.|imately)?)\s+(\d+(?:\.\d+)?)",
                                    "$2", RegexOptions.IgnoreCase);

            // Replace unicode dashes that may slip through
            content = content.Replace('\u2013', '-').Replace('\u2014', '-');

            // Collect all numbers present in the section (integers or decimals)
            var nums = new List<double>();
            foreach (Match nm in Regex.Matches(content, @"\d+(?:\.\d+)?"))
            {
                if (double.TryParse(nm.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out double val))
                    nums.Add(val);
            }

            if (nums.Count == 0) return (null, null);

            // The min/max of the numbers in the text
            double min = nums.Min();
            double max = nums.Max();
            return (min, max);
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

        private void PrecomputeFishingConditions()
        {
            if (bomLocationForecasts == null) return;

            // (Optional) reset debug log each run
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FishingDebug.txt");
            try { File.WriteAllText(logPath, "=== Fishing Conditions Debug ===\r\n"); } catch { }

            var t = GetThresholds();

            foreach (var regionKvp in bomLocationForecasts)
            {
                string regionName = regionKvp.Key;
                var region = regionKvp.Value;

                foreach (var kvp in region)
                {
                    DateTime dayDate = kvp.Key;
                    DayInfo day = kvp.Value;

                    // Use the full Weather block if present
                    string sourceText = !string.IsNullOrWhiteSpace(day.Weather)
                        ? day.Weather
                        : $"Winds: {day.Wind}\nSeas: {day.Tides}\nSwell: {day.Swell}";

                    var (maxWind, maxSeas, maxSwell) = ExtractExtrema(sourceText);

                    // Compare by MAX (worst-case) to user thresholds
                    bool windOK = !t.WindEnabled || (maxWind.HasValue && maxWind.Value <= t.MaxWind);
                    bool seasOK = !t.SeasEnabled || (maxSeas.HasValue && maxSeas.Value <= t.MaxSeas);
                    bool swellOK = !t.SwellEnabled || (maxSwell.HasValue && maxSwell.Value <= t.MaxSwell);

                    day.IsGoodForFishing = windOK && seasOK && swellOK;

                    // Debug log (kept concise but useful)
                    var sbDbg = new StringBuilder();
                    sbDbg.AppendLine($"Region: {regionName}");
                    sbDbg.AppendLine($"  Date: {dayDate:yyyy-MM-dd}");
                    sbDbg.AppendLine($"  WIND: max={maxWind?.ToString() ?? "null"} thr={t.MaxWind}  enabled={t.WindEnabled}  -> ok={windOK}");
                    sbDbg.AppendLine($"  SEAS: max={maxSeas?.ToString() ?? "null"} thr={t.MaxSeas}  enabled={t.SeasEnabled}  -> ok={seasOK}");
                    sbDbg.AppendLine($"  SWEL: max={maxSwell?.ToString() ?? "null"} thr={t.MaxSwell} enabled={t.SwellEnabled} -> ok={swellOK}");
                    sbDbg.AppendLine($"  RESULT: {day.IsGoodForFishing}");
                    var snippet = sourceText.Replace("\r", " ").Replace("\n", " ");
                    if (snippet.Length > 160) snippet = snippet.Substring(0, 160) + "…";
                    sbDbg.AppendLine($"  TEXT: {snippet}");
                    sbDbg.AppendLine();

                    try { File.AppendAllText(logPath, sbDbg.ToString()); } catch { }
                }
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
            PrecomputeFishingConditions();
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
