using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace WeatherGUI
{
    internal class StringFunctions
    {
        private bool textDebugDumpEnabled = false;

        public void PrecomputeFishingConditions(BOMfunctions.Thresholds t, Dictionary<string, Dictionary<DateTime, DayInfo>> bomLocationForecasts)
        {
            if (bomLocationForecasts == null) return;

            // (Optional) reset debug log each run
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FishingDebug.txt");
            try { File.WriteAllText(logPath, "=== Fishing Conditions Debug ===\r\n"); } catch { }

            //var t = GetThresholds();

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



        //Finds Min and Max values from a specific section in the text
        //Tested with bulk logs from BOM forecasts (Works very well)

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


    } 
}
