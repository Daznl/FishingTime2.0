import requests
from bs4 import BeautifulSoup
import re
import json
import time
from urllib.parse import urljoin

BASE_URL = "https://www.willyweather.com.au"

WA_REGIONS = [
    "gascoyne",
    "goldfields",
    "great-southern",
    "kimberley", 
    "midwest",
    "peel",
    "perth",
    "pilbara",
    "south-west",
    "wheatbelt"
]

def get_location_links_from_region(region):
    region_url = f"{BASE_URL}/wa/{region}.html"
    print(f"[INFO] Scanning region: {region_url}")
    
    response = requests.get(region_url)
    if response.status_code != 200:
        print(f"[WARN] Failed to load region page: {region_url}")
        return []

    soup = BeautifulSoup(response.text, "html.parser")
    links = []

    for a in soup.select("a[href^='/wa/']"):
        href = a.get("href")
        if re.match(r"^/wa/[^/]+/[^/]+\.html$", href):
            links.append(urljoin(BASE_URL, href))

    return links

def extract_location_data(location_url):
    try:
        response = requests.get(location_url)
        if response.status_code != 200:
            print(f"[WARN] Failed to load: {location_url}")
            return None

        match = re.search(r"ww\.location\s*=\s*(\{.*?\});", response.text)
        if not match:
            print(f"[SKIP] No location JSON found: {location_url}")
            return None

        location_json = json.loads(match.group(1))
        return {
            "id": location_json["id"],
            "name": location_json["name"],
            "lat": location_json["lat"],
            "lng": location_json["lng"],
            "region": location_json.get("region", ""),
            "state": location_json.get("state", "WA"),
            "url": location_url
        }
    except Exception as e:
        print(f"[ERROR] {location_url}: {e}")
        return None

def main():
    all_location_urls = set()

    for region in WA_REGIONS:
        links = get_location_links_from_region(region)
        all_location_urls.update(links)
        time.sleep(1)

    print(f"\n[INFO] Total unique location pages found: {len(all_location_urls)}\n")

    all_locations = []
    for i, url in enumerate(sorted(all_location_urls)):
        print(f"[{i+1}/{len(all_location_urls)}] Scraping: {url}")
        data = extract_location_data(url)
        if data:
            all_locations.append(data)
        time.sleep(0.5)

    with open("willyweather_wa_locations.json", "w", encoding="utf-8") as f:
        json.dump(all_locations, f, indent=2)

    print(f"\n✅ Done. Collected {len(all_locations)} locations.")
    print("📄 Output saved to willyweather_wa_locations.json")

if __name__ == "__main__":
    main()