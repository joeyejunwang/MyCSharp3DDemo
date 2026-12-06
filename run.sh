#!/usr/bin/env bash

# Move to the directory where this script is located
cd "$(dirname "$0")" || exit

PORT=8000
URL="http://localhost:$PORT"

echo "Starting Python HTTP server at $URL..."

# Open the default browser after a brief delay (works on Windows Git Bash, macOS, and Linux)
(sleep 1 && (start "" "$URL" 2>/dev/null || open "$URL" 2>/dev/null || xdg-open "$URL" 2>/dev/null)) &

# Start Python server (falls back to 'py' if 'python' isn't in PATH on Windows)
if command -v python &>/dev/null; then
    python -m http.server $PORT
elif command -v python3 &>/dev/null; then
    python3 -m http.server $PORT
else
    py -m http.server $PORT
fi