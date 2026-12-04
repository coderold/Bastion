#!/usr/bin/env bash
# Bastion end-to-end verification: builds, tests, boots the server on a fresh
# database, and drives every API rule with curl. Prints PASS/FAIL per check.
#
# Usage:  bash scripts/verify-e2e.sh
# Needs:  .NET 10 SDK, curl. (Docker/SQL Server are a separate round.)
set -uo pipefail

cd "$(dirname "$0")/.."
PASS=0; FAIL=0
URL=http://localhost:5258
KEY="b0a122f924ed252adea643439edba95b882779996c264b63"
LOG=/tmp/bastion-e2e.log

check() { # check <name> <expected> <actual>
  if [[ "$2" == "$3" ]]; then echo "PASS  $1"; PASS=$((PASS+1));
  else echo "FAIL  $1 (expected $2, got $3)"; FAIL=$((FAIL+1)); fi
}
code() { curl -s -o /dev/null -w "%{http_code}" "$@"; }
body() { curl -s "$@"; }

echo "== 1/5 build + unit/integration tests =="
dotnet build Bastion.slnx -v q || { echo "FAIL  build"; exit 1; }
dotnet test Bastion.Server.Tests -v q --no-build || { echo "FAIL  tests"; exit 1; }
echo "PASS  build + tests"

echo "== 2/5 boot server on a fresh DB =="
pkill -f "Bastion.Server" 2>/dev/null; sleep 1
( cd Bastion.Server && rm -f bastion.db* && \
  ASPNETCORE_ENVIRONMENT=Development \
  dotnet run --no-launch-profile --urls $URL > $LOG 2>&1 & )
for i in $(seq 1 30); do curl -s -o /dev/null $URL/health && break; sleep 1; done
check "health 200 (no key)" 200 "$(code $URL/health)"

echo "== 3/5 auth rules =="
R=$(body -X POST $URL/api/auth/register -H "X-Api-Key: $KEY" -H "Content-Type: application/json" \
     -d '{"email":"p1@example.com","password":"supersecret1","displayName":"Player One"}')
TOKEN=$(echo "$R" | grep -o '"token":"[^"]*' | cut -d'"' -f4)
check "register returns token" 1 $([[ -n "$TOKEN" ]] && echo 1)
check "register (new email) 200" 200 "$(code -X POST $URL/api/auth/register -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d '{"email":"p2@example.com","password":"supersecret1"}')"
check "register (duplicate email) 409" 409 "$(code -X POST $URL/api/auth/register -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d '{"email":"p1@example.com","password":"supersecret1"}')"
G1=$(body -X POST $URL/api/auth/guest -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d '{"deviceId":"dev-a"}')
G2=$(body -X POST $URL/api/auth/guest -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d '{"deviceId":"dev-a"}')
U1=$(echo "$G1" | grep -o '"userId":"[^"]*' | cut -d'"' -f4)
U2=$(echo "$G2" | grep -o '"userId":"[^"]*' | cut -d'"' -f4)
check "guest same device -> same user" 1 $([[ "$U1" == "$U2" ]] && echo 1)
check "no api key -> 401" 401 "$(code -X POST $URL/auth/x -H "Content-Type: application/json" -d '{}')"

echo "== 4/5 leaderboard rules =="
A="-H X-Api-Key:$KEY -H Authorization:Bearer\ $TOKEN"
S1=$(body -X POST $URL/api/leaderboard/main/submit -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"score":500}')
S2=$(body -X POST $URL/api/leaderboard/main/submit -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"score":300}')
S3=$(body -X POST $URL/api/leaderboard/main/submit -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"score":900}')
check "lower score does not improve" false "$(echo "$S2" | grep -o '"improved":[^,}]*' | cut -d: -f2)"
check "higher score improves" true "$(echo "$S3" | grep -o '"improved":[^,}]*' | cut -d: -f2)"
TOP=$(body "$URL/api/leaderboard/main/top?count=10" -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN")
check "top contains 900 best" 1 $(echo "$TOP" | grep -q 900 && echo 1)
RANK=$(body $URL/api/leaderboard/main/rank -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN")
check "rank responds" 1 $(echo "$RANK" | grep -q '"rank"' && echo 1)
check "unauthed submit -> 401" 401 "$(code -X POST $URL/api/leaderboard/main/submit -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d '{"score":1}')"

echo "== 5/5 cloud save rules =="
check "save put 200" 200 "$(code -X PUT $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"level":7,"coins":250}')"
check "save get roundtrip" 1 $(body $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" | grep -q '"coins":250' && echo 1)
S2TOK=$(body -X POST $URL/api/auth/guest -H "X-Api-Key: $KEY" -H "Content-Type: application/json" -d '{"deviceId":"dev-b"}' | grep -o '"token":"[^"]*' | cut -d'"' -f4)
check "fresh player save -> 404" 404 "$(code $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $S2TOK")"
BIGFILE=$(mktemp)
python3 -c "import json,sys;sys.stdout.write(json.dumps({'blob':'x'*1100000}))" > "$BIGFILE" 2>/dev/null \
  || printf '{"blob":"%s"}' "$(head -c 1100000 /dev/zero | tr '\0' 'x')" > "$BIGFILE"
check "save >1MB -> 413" 413 "$(code -X PUT $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" --data-binary @"$BIGFILE")"
rm -f "$BIGFILE"
check "bad json -> 400" 400 "$(code -X PUT $URL/api/save -H "X-Api-Key: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d 'not-json')"

pkill -f "Bastion.Server" 2>/dev/null
echo
echo "RESULT: $PASS passed, $FAIL failed  (server log: $LOG)"
[[ $FAIL -eq 0 ]] && echo "ALL GREEN" || echo "HAS FAILURES"
