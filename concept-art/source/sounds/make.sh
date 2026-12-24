#!/bin/bash
# Makes the sounds of the game: make.sh effects | voices | all, or make.sh add <name>... for a few new or changed ones, while all the others stay as they are
# Effects are calculated from noise, resonances and sine waves (python3 with numpy, and ffmpeg). Voices are spoken by Piper, run getvoices.sh once before.
# The work folder is HD_SOUNDS or /tmp/hearth-sounds. The results go to Assets/Resources/Sounds and Voices, together with SoundList.txt.
set -e; cd "$(dirname "$0")"; export HD_SOUNDS=${HD_SOUNDS:-/tmp/hearth-sounds} PYTHONDONTWRITEBYTECODE=1; mkdir -p "$HD_SOUNDS"; R=../../../Assets/Resources
if [ "$1" = add ]; then shift; rm -rf "${HD_SOUNDS:?}/new"; HD_NEW="$HD_SOUNDS/new"; HD_SOUNDS="$HD_NEW" python3 recipes_life.py "$@"; python3 pack.py "$HD_NEW/snd" "$HD_NEW/say" "$R" add; exit; fi
if [ "$1" = effects ] || [ "$1" = all ]; then rm -rf "${HD_SOUNDS:?}/snd"; python3 recipes_life.py; fi
if [ "$1" = voices ] || [ "$1" = all ]; then rm -rf "${HD_SOUNDS:?}/say"; "$HD_SOUNDS/tts/venv/bin/python" voices.py; fi
python3 pack.py "$HD_SOUNDS/snd" "$HD_SOUNDS/say" "$R"
