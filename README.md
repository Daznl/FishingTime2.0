# Fishing Time Application

Fishing weather application that helps the user quickly determine the best times and places to go fishing.
<img width="860" height="452" alt="image" src="https://github.com/user-attachments/assets/d8ecd1ee-26dd-40bc-bf49-48529d165cba" />

https://github.com/user-attachments/assets/d0c4c8b0-4098-4c45-8f89-390c24f9b565

Data is pulled from bureau of meteorology (BOM). 

The user is able to specify the maximum values for wind, Seas and Swells (all values I have learnt dictate what is a good fishing time). The application then filters the locational data provided by the BOM and highlight the location in blue that are within the user perameters. The user can click on the locations to recieve a more detailed description of the weather in those locations. Pressing the next and previous tabs will cycle through the days that have avaliable data. 

## Other applications include:

### WillyWeatherWebScapper (Python):

I built this scraper after realising that manually collecting WillyWeather location IDs was becoming a major bottleneck in my project. WillyWeather exposes useful weather data through its API, but accessing it requires location IDs that aren’t documented or easily visible on the website. At first, I was clicking through individual location pages and inspecting HTML to find each ID, but this quickly became unmanageable once I discovered there were over 4,500 locations across Western Australia, most of them along the coast.

To support a fishing-focused weather application, I needed a complete and reliable dataset of locations so I could later determine which points were relevant, group nearby locations, and select only the ones worth querying via the paid API. Building a scraper allowed me to automate this discovery step, extract all available location metadata in one pass, and store it locally for analysis and filtering. This made it possible to experiment with ideas like finding the nearest stations to a coordinate, understanding how WillyWeather generalises forecasts, and reducing unnecessary API calls by identifying shared or redundant data sources.

In short, the scraper exists to turn an opaque, manual process into a reusable dataset that the rest of the application can build on, making the overall system faster, cheaper to run, and easier to extend as the app becomes more accurate over time.

## Future work:

Future work will focus on retrieving more detailed, location-specific weather data once the user has selected an area of interest. At this stage, the application will make targeted calls to WillyWeather’s paid API to obtain higher-resolution forecasts, including predicted minimum and maximum wind speeds, swell conditions, and tides. In addition to absolute values, average rate of change will be calculated to avoid misleading results caused by brief calm periods that do not represent overall conditions. The supporting logic for these calculations and data retrieval is already implemented in the codebase and can be found in Calculations.cs and WeatherDataFetcher.cs.



