import requests
import json

# This is a placeholder URL, you will need to find the correct one for forecast districts
arcgis_url = "https://hosting.wsapi.cloud.bom.gov.au/arcgis/rest/services/flood/National_Flood_Gauge_Network/MapServer/2" # Example URL for "Forecast locations" layer

# Construct the query for the service
query_url = f"{arcgis_url}/query?where=1=1&outFields=*&outSR=4326&f=geojson" # Get all fields in GeoJSON format

try:
    response = requests.get(query_url)
    response.raise_for_status() # Raise an exception for bad status codes
    data = response.json()

    with open("bom_forecast_districts.geojson", "w") as f:
        json.dump(data, f, indent=4)

    print("GeoJSON file 'bom_forecast_districts.geojson' created successfully.")
except requests.exceptions.RequestException as e:
    print(f"Error fetching data: {e}")
except Exception as e:
    print(f"An error occurred: {e}")