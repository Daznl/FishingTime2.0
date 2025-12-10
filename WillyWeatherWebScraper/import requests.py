import requests
from bs4 import BeautifulSoup
import re
import json
import time

BASE_URL = "https://www.willyweather.com.au"

def get_region_links():
    response = requests.get(f"{BASE_URL}/wa/")
    soup = BeautifulSoup(response.text, 'html.parser')
    return [BASE_URL + a['href'] for a in soup.select("ul.directory-list a")]

def get_location_links(region_url):
    response = requests.get(region_url)
    soup = BeautifulSoup(response.text, 'html.parser')
    return [BASE_URL + a['href'] for a in soup.select("ul.directory-list a")]

def extract_location_data(location_url):
    try:
        response = requests.get(location_url)
        match = re.search(r"ww\.location\s*=\s*(\{.*?\});", response.text)
        if match:
            location_json = json.loads(match.group(1))
            return {
                "id": location_json["id"],
                "name": location_json["name"],
                "lat": location_json["lat"],
                "lng": location_json["lng"],
                "region": location_json["region"],
                "url": location_url
            }
    except Exception as e:
        print(f"Failed at {location_url}: {e}")
    return None

def main():
    all_locations = []
    region_links = get_region_links()

    for region in region_links:
        print(f"Scanning region: {region}")
        location_links = get_location_links(region)
        for loc in location_links:
            data = extract_location_data(loc)
            if data:
                all_locations.append(data)
                print(f"✓ {data['name']} ({data['id']})")
            time.sleep(0.5)  # to be polite to the server

    # Save results
    with open("willyweather_wa_locations.json", "w") as f:
        json.dump(all_locations, f, indent=2)

    print(f"\nCollected {len(all_locations)} locations.")

if __name__ == "__main__":
    main()