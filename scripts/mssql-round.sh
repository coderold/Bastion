#!/usr/bin/env bash
# SQL Server behavioral round: signs in a guest, submits, reads top,
# and round-trips a save. Run while the SqlServer-mode server is on :5260.
set -uo pipefail
URL=${URL:-http://localhost:5260}
KEY=${KEY:-b0a122f924ed252adea643439edba95b882779996c264b63}
DID=dev-mssql-$RANDOM

echo "== guest sign-in =="
R=$(curl -s -X POST $URL/api/auth/guest -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d "{\"deviceId\":\"$DID\"}")
echo "$R"
TOKEN=$(echo "$R" | grep -o '"token":"[^"]*' | cut -d'"' -f4)
[ -n "$TOKEN" ] || { echo "no token, aborting"; exit 1; }

echo; echo "== submit 750 =="
curl -s -X POST $URL/api/leaderboard/main/submit -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"score":750}'; echo

echo; echo "== submit 400 (should not improve) =="
curl -s -X POST $URL/api/leaderboard/main/submit -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"score":400}'; echo

echo; echo "== top 10 =="
curl -s "$URL/api/leaderboard/main/top?count=10" -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN"; echo

echo; echo "== rank =="
curl -s "$URL/api/leaderboard/main/rank" -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN"; echo

echo; echo "== save put =="
curl -s -X PUT $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"level":7,"coins":250}'; echo

echo; echo "== save get =="
curl -s $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN"; echo
