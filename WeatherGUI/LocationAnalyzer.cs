using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http;           // for HttpClient, HttpRequestMessage, etc.
using System.Net.Http.Headers;   // if you set headers (optional)
using System.IO;              // File, Stream, StreamReader, Path, etc.
using System.Windows.Forms;   // MessageBox, Form, Application, etc.

namespace WeatherGUI
{
    public class LocationAnalyzer
    {
        private static string APIKey = "ZmJiOTQxYzkxYWNiNGFkMzYwYmQ4MT";
        private static string BASE_URL = "https://api.willyweather.com.au/v2/";
        private static string[] weatherTypes = new[] { "swell", "tides", "general" };

        private static List<(string Name, double Lat, double Lng)> locations = new List<(string, double, double)>
        {
            ("Broome", -17.9, 122.2),
            ("Port Hedland", -20.7926, 118.6326),
            ("Onslow", -21.6382, 115.1134),
            ("Gnaraloo", -23.8217, 113.5263),
            ("Carnarvon", -24.8826, 113.6571),
            ("Monkey Mia", -25.7953, 113.7191),
            ("Kalbarri", -27.7131, 114.1639),
            ("Geraldton", -28.7790, 114.6146),
            ("Leeman", -29.6440, 114.9840),
            ("Jurien Bay", -30.3000, 115.0220),
            ("Lancelin", -31.0270, 115.3330),
            ("Perth", -31.9523, 115.8613),
            ("Mandurah", -32.5265, 115.7214),
            ("Bunbury", -33.3270, 115.6410),
            ("Busselton", -33.6500, 115.3470),
            ("Margaret River", -33.9535, 115.0757),
            ("Augusta", -34.3195, 115.1552),
            ("Walpole", -34.9460, 116.7300),
            ("Albany", -35.0236, 117.8845),
            ("Esperance", -33.8615, 121.8897)
        };

        public static async Task AnalyzeAll()
        {
            HttpClient client = new HttpClient();
            List<string> resultArray = new List<string>();
            string outputPath = "LocationResults.txt";

            foreach (var loc in locations)
            {
                string url = $"{BASE_URL}{APIKey}/search/closest.json?lat={loc.Lat}&lng={loc.Lng}&weatherTypes=swell,tides,general&units=distance:km";

                try
                {
                    string response = await client.GetStringAsync(url);
                    JObject json = JObject.Parse(response);

                    int swellId = json["swell"]?[0]?["id"]?.Value<int>() ?? -1;
                    int tideId = json["tides"]?[0]?["id"]?.Value<int>() ?? -1;
                    int generalId = json["general"]?[0]?["id"]?.Value<int>() ?? -1;

                    string entry = $"[\"{loc.Name}\", {loc.Lng}, {loc.Lat}, {swellId}, {tideId}, {generalId}]";
                    resultArray.Add(entry);

                    Console.WriteLine(entry);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error fetching data for {loc.Name}: {ex.Message}");
                }
            }

            Console.WriteLine("\nAll location results:");
            foreach (var entry in resultArray)
            {
                Console.WriteLine(entry);
            }

            await File.WriteAllLinesAsync(outputPath, resultArray);
            Console.WriteLine($"All location results saved to {outputPath}");
        }
    }
}

