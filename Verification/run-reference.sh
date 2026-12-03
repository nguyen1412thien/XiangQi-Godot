#!/usr/bin/env bash
set -euo pipefail
verification=$(cd "$(dirname "$0")" && pwd)
workspace=$(cd "$verification/../.." && pwd)
reference="$workspace/XiangQi-Web"
revision=9b746482f6c01b5ad093c34998eb1955a044250a
bench=$(mktemp -d)
server_pid=
trap 'if [[ -n "$server_pid" ]]; then kill "$server_pid" 2>/dev/null || true; fi; rm -rf "$bench"' EXIT

mkdir "$bench/source"
git -C "$reference" archive "$revision" | tar -xf - -C "$bench/source"
# Prevent any player data in the archived commit from affecting these captures.
if [[ -d "$bench/source/data" ]]; then mv "$bench/source/data" "$bench/original-data"; fi
mkdir -p "$bench/source/data/saved_games"
npm install --prefix "$bench" playwright-core@1.65.2 --no-audit --no-fund

export PLAYWRIGHT_ROOT="$bench"
export WEB_ORIGIN=http://127.0.0.1:18766
(
  cd "$bench/source"
  exec python3 -c 'import sys; sys.path.insert(0, "server"); from server import XiangqiHandler, ThreadingHTTPServer; ThreadingHTTPServer(("127.0.0.1", 18766), XiangqiHandler).serve_forever()'
) >"$bench/server.log" 2>&1 &
server_pid=$!
curl -fsS --retry 5 --retry-connrefused --retry-delay 1 "$WEB_ORIGIN/api/state" >/dev/null
kill -0 "$server_pid"

node "$verification/capture-web.mjs" "$verification/web-baseline"
CAPTURE_MATRIX=1 node "$verification/capture-web.mjs" "$verification/web-matrix"
CAPTURE_TIMELINE=1 node "$verification/capture-web.mjs" "$verification/web-timeline"
CAPTURE_INTERACTIONS=1 node "$verification/capture-web.mjs" "$verification/web-interactions"
node "$verification/capture-audio.mjs" "$verification/web-audio"
node "$verification/generate-rules-fixtures.mjs" "$bench/source/web/js/xiangqi.js" "$verification/rules-fixtures.json"
