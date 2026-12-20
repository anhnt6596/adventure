#!/bin/sh
# Headless render of a mockup page for checking a figure.
# usage: sh shot.sh <page.html> "<query>" <out.png>
#   e.g. sh shot.sh admirals.html "t=2&focus=1&fcam=25&zoom=1.0" front.png
# Pages under Docs/ui-mockups; out goes to the session scratchpad (SCRATCH env) or the current folder.
# file:// URL, not the live server: the live-reload connection keeps headless Chrome from finishing.
PAGE="$1"; Q="$2"; OUT="${SCRATCH:-.}/$3"
ROOT="C:/Users/anhnt/OneDrive/Desktop/New%20folder/adventure/Docs/ui-mockups"
timeout 100 "/c/Program Files/Google/Chrome/Application/chrome.exe" --headless=new --use-angle=swiftshader \
  --enable-unsafe-swiftshader --window-size=800,700 --hide-scrollbars --virtual-time-budget=6000 \
  --user-data-dir="${SCRATCH:-.}/chrome-prof" --screenshot="$OUT" "file:///$ROOT/$PAGE?$Q" > /dev/null 2>&1
ls "$OUT"
