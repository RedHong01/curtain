#!/bin/bash
# usage: run_probe.sh <Probe.app> <outDir> [extra player args]; launches without taking focus, waits, then reports.
app="$1"; out="$2"; shift 2; game=com.DefaultCompany.2D-URP
id=$(/usr/libexec/PlistBuddy -c "Print CFBundleIdentifier" "$app/Contents/Info.plist")
[ "$id" = "$game" ] && { echo "REFUSING: probe still uses the real game's bundle id $id"; exit 1; }
before=$(defaults read $game | shasum)
rm -rf "$out"; mkdir -p "$out"
open -g -n "$app" --args -fontProbe "$out" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile "$out/player.log" "$@"
for i in $(seq 1 80); do [ -f "$out/DONE" ] && break; sleep 0.5; done
sleep 1
pid=$(pgrep -f "$app/Contents/MacOS/" | head -1); [ -n "$pid" ] && { echo "still running, stopping my own probe pid $pid"; kill "$pid"; }
[ -f "$out/DONE" ] && echo "probe ($id) finished after ~$((i/2))s" || echo "PROBE DID NOT FINISH"
[ "$before" = "$(defaults read $game | shasum)" ] && echo "real game's preferences untouched" || echo "WARNING: real game's preferences changed"
cat "$out/probe.log" 2>/dev/null
