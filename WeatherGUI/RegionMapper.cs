using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WeatherGUI
{
    public static class RegionMapper
        {
            // Maps BOM region → list of WillyWeather sub-location names
            public static Dictionary<string, List<string>> RegionLocationMap = new Dictionary<string, List<string>>
        {
            // Fill these with actual WillyWeather location names grouped by BOM region
            { "North Kimberley Coast", new List<string> { /* "Kalumburu", "Wyndham", ... */ } },
            { "West Kimberley Coast", new List<string> { /* "Broome", ... */ } },
            { "Pilbara Coast: East", new List<string> { /* "Port Hedland", ... */ } },
            { "Pilbara Coast: West", new List<string> { /* "Exmouth", ... */ } },
            { "Gascoyne Coast", new List<string> { /* "Carnarvon", ... */ } },
            { "Geraldton Coast", new List<string> { /* "Geraldton", ... */ } },
            { "Perth Coast", new List<string> { /* "Fremantle", "Rottnest Island", ... */ } },
            { "Bunbury Coast", new List<string> { /* "Bunbury", ... */ } },
            { "Albany Coast", new List<string> { /* "Albany", ... */ } },
            { "Esperance Coast", new List<string> { /* "Esperance", ... */ } }
        };

            // Maps WillyWeather sub-location name → Location ID for API use
            public static Dictionary<string, int> LocationNameToIdMap = new Dictionary<string, int>
            {
                // Fill these out with the correct name → ID pairings from WillyWeather
                // e.g.
                // { "Fremantle", 14500 },
                // { "Rottnest Island", 14501 },
                // { "Bunbury", 14502 },
            };

            // Helper: Get location ID from region + sub-location
            public static int? GetLocationId(string region, string subLocation)
            {
                if (RegionLocationMap.TryGetValue(region, out var subLocations) && subLocations.Contains(subLocation))
                {
                    if (LocationNameToIdMap.TryGetValue(subLocation, out int id))
                        return id;
                }
                return null;
            }
    }
}
