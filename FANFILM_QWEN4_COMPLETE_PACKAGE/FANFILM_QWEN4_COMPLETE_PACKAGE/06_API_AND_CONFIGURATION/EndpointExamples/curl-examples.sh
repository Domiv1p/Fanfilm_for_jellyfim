#!/usr/bin/env bash
# Safe placeholder examples for verifying FanFilm v4.0.0.0 endpoints against localhost Jellyfin 12.4
BASE="http://127.0.0.1:8096"
TOKEN="YOUR_JELLYFIN_ACCESS_TOKEN"
AUTH='Authorization: MediaBrowser Client="FanFilmTest", Device="Dev", DeviceId="dev-1", Version="4.0.0", Token="'"$TOKEN"'"'

curl -s "$BASE/health" && echo ""
curl -s "$BASE/FanFilm/Status" | jq .
curl -s "$BASE/FanFilm/Coverage" | jq .
curl -s -H "$AUTH" "$BASE/FanFilm/Search?query=dark&mediaType=Series" | jq '.Items | length'
curl -s -H "$AUTH" "$BASE/FanFilm/Catalog/public_domain?mediaType=Movie" | jq '.Items | length'
curl -s -H "$AUTH" "$BASE/FanFilm/Anime/Trending?page=1" | jq '.Items | length'
curl -s -H "$AUTH" "$BASE/FanFilm/OEmbed?url=https%3A%2F%2Fvimeo.com%2F76979871" | jq .
curl -s -X POST -H "$AUTH" "$BASE/FanFilm/Connections/Test" | jq .
