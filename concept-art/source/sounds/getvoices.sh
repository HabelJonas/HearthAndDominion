#!/bin/bash
# Fetches Piper and the four voices (about 315 MB) into the work folder and checks them against the published checksums. Only needed to make new spoken lines.
S=${HD_SOUNDS:-/tmp/hearth-sounds}; B=https://huggingface.co/rhasspy/piper-voices/resolve/main; mkdir -p "$S/tts" "$S/voices"
( cd "$S/tts" && python3 -m venv --clear --system-site-packages venv && ./venv/bin/python -m pip install -q --disable-pip-version-check --only-binary :all: --no-cache-dir piper-tts==1.9.2 onnxruntime==1.32.0 2>&1 | tail -3 ) &
for f in de/de_DE/thorsten/medium/de_DE-thorsten-medium de/de_DE/thorsten_emotional/medium/de_DE-thorsten_emotional-medium de/de_DE/kerstin/low/de_DE-kerstin-low el/el_GR/rapunzelina/medium/el_GR-rapunzelina-medium; do
  ( n=${f##*/}; d=$S/voices/$n; mkdir -p "$d"; curl -sfL --max-time 900 -o "$d/$n.onnx.json" "$B/$f.onnx.json"; want=$(curl -sI --max-time 30 "$B/$f.onnx" | tr -d '\r"' | awk 'tolower($1)=="x-linked-etag:"{print $2}'); curl -sfL --max-time 900 -o "$d/$n.onnx" "$B/$f.onnx"; have=$(sha256sum "$d/$n.onnx" | cut -d' ' -f1); [ -n "$want" ] && [ "$want" = "$have" ] && echo "$n ok" || echo "$n WRONG: want $want, have $have" ) &
done; wait
