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
        public Dictionary<string, bool> RegionFishingStatus;

        private readonly StringFunctions _strings = new StringFunctions();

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

            RegionFishingStatus = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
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

                var t = GetThresholds();
                _strings.PrecomputeFishingConditions(t, bomLocationForecasts);
                RefreshRegionFishingStatus();
            }
            catch (Exception ex)
            {
                // Let the caller know something went wrong
                MessageBox.Show("Error loading BOM locations:\n" + ex,
                    "BOM Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw; // optional: rethrow if you want DisplayBomRegionsAsync to also handle it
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
                _svgRenderer = SvgRegionLoader.Attach(hostPanel,svgPath,svgToBom,bomName =>
                {
                    if (RegionFishingStatus == null || RegionFishingStatus.Count == 0)
                        return true; // default: show as "good" if we don't know

                    string? key = FindBomKey(bomName);
                    if (key == null)
                        return true;

                    return RegionFishingStatus.TryGetValue(key, out bool isGood) && isGood;
                });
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

            lastRegionClicked = dictKey;

            var forecastData = bomLocationForecasts[dictKey];
            var orderedDates = forecastData.Keys.OrderBy(d => d).ToList();
            if (orderedDates.Count == 0) return;

            currentDayIndex = Math.Max(0, Math.Min(currentDayIndex, orderedDates.Count - 1));

            var date = orderedDates[currentDayIndex];
            var dayInfo = forecastData[date];

            // ✅ All the messy parsing lives in StringFunctions now
            var (winds, seas, swell, weatherTextOnly) = _strings.ExtractMarineSections(dayInfo);

            string text = _strings.BuildRegionForecastText(date, winds, seas, swell, weatherTextOnly);
            _regionForecast.Text = text;

            _regionName.Text = date.ToString("dddd, dd/MM/yyyy");
        }

        public void NextDay()
        {
            if (lastRegionClicked == null) return;
            if (currentDayIndex < 2) // don’t go past 2
            {
                currentDayIndex++;
                RefreshRegionFishingStatus();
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
                RefreshRegionFishingStatus();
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

        public void RecomputeFishingConditionsAndRepaint()
        {
            var t = GetThresholds();
            _strings.PrecomputeFishingConditions(t, bomLocationForecasts);
            RefreshRegionFishingStatus();
            _svgRenderer?.RequestRepaint();
        }


        //Not a API key Btw
        //Since SVG labels may differ slightly from BOM forecast keys (capitalisation, spacing, etc.),
        //the function tries three levels of matching.
        private string? FindBomKey(string clickedName)
        {
            if (bomLocationForecasts == null || bomLocationForecasts.Count == 0) return null;

            string normClicked = _strings.NormalizeString(clickedName);

            // 1) exact (fast)
            if (bomLocationForecasts.ContainsKey(clickedName)) return clickedName;

            // 2) normalized equality (case-insensitive)
            var exactNorm = bomLocationForecasts.Keys
                .FirstOrDefault(k => string.Equals(_strings.NormalizeString(k), normClicked, StringComparison.OrdinalIgnoreCase));
            if (exactNorm != null) return exactNorm;

            // 3) prefix match on the text before the colon (safety)
            string clickedPrefix = normClicked.Split(':')[0];
            var prefix = bomLocationForecasts.Keys.FirstOrDefault(
                k => string.Equals(_strings.NormalizeString(k).Split(':')[0], clickedPrefix, StringComparison.OrdinalIgnoreCase));

            return prefix;
        }

        private void RefreshRegionFishingStatus()
        {
            RegionFishingStatus.Clear();

            if (bomLocationForecasts == null || bomLocationForecasts.Count == 0)
                return;

            foreach (var kvp in bomLocationForecasts)
            {
                string regionKey = kvp.Key;
                var forecastData = kvp.Value;

                var orderedDates = forecastData.Keys.OrderBy(d => d).ToList();
                if (orderedDates.Count == 0)
                    continue;

                int idx = Math.Max(0, Math.Min(currentDayIndex, orderedDates.Count - 1));
                var date = orderedDates[idx];

                bool isGood = forecastData[date].IsGoodForFishing;
                RegionFishingStatus[regionKey] = isGood;
            }
        }


    }
}
