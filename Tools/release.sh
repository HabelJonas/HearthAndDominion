#!/bin/bash
# Builds the game for Linux and Windows on this computer and puts both on the release page on GitHub.
#
#   Tools/release.sh                build both and pack them into Builds/Release
#   Tools/release.sh --publish      the same, then create the release v<version> with both downloads
#   Tools/release.sh --only-pack    pack what was built last, without building again (goes with --publish)
#
# The version is bundleVersion in ProjectSettings/ProjectSettings.asset. Raise it and commit before a new release.
# What is new goes into Tools/release-notes.md. The page is made from the commit that is checked out, and it has to be on GitHub already.
set -euo pipefail
cd "$(dirname "$0")/.."; root=$PWD; out=$root/Builds/Release
publish=; build=1; for a in "$@"; do case $a in --publish) publish=1;; --only-pack) build=;; *) sed -n '2,9p' "$0" | cut -c3-; exit 2;; esac; done
stop() { echo "release: $*" >&2; exit 1; }

version=$(sed -n 's/^  bundleVersion: //p' ProjectSettings/ProjectSettings.asset); [[ $version =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || stop "bundleVersion is '$version', it should look like 1.2.3"
tag=v$version; name=HearthAndDominion-$version; commit=$(git rev-parse HEAD)
editor=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt); unity=${UNITY:-$HOME/Unity/Hub/Editor/$editor/Editor/Unity}

# ---------- everything that can go wrong is looked at before the long part ----------
if [ -n "$build" ]; then
  [ -x "$unity" ] || stop "Unity $editor is not at $unity (set UNITY= to its place)"
  [ -d "$(dirname "$unity")/Data/PlaybackEngines/WindowsStandaloneSupport" ] || stop "Unity cannot build for Windows yet: unity install-modules --editor-version $editor -m windows-mono"
  pgrep -f "Editor/Unity .*-projectPath $root( |$)" >/dev/null && stop "the project is open in the Unity editor, close it first"
  pgrep -f "$root/Builds/.*/HearthAndDominion" >/dev/null && stop "the game is running from the Builds folder, close it first"
fi
if [ -n "$publish" ]; then
  gh auth status >/dev/null 2>&1 || stop "gh is not logged in: gh auth login"
  [ -z "$(git status --porcelain --untracked-files=no)" ] || stop "there are changes that are not committed, so nobody could tell what is in this release"
  git fetch -q origin; [ -n "$(git branch -r --contains "$commit")" ] || stop "commit ${commit:0:7} is not on GitHub yet: git push"
  gh release view "$tag" >/dev/null 2>&1 && stop "$tag is out already. Raise bundleVersion in ProjectSettings/ProjectSettings.asset"
fi

if [ -n "$publish" ] && [ -z "$build" ]; then
  for target in Windows Linux; do stamp=Builds/$target/HearthAndDominion_Data/stamp.txt; [ -f $stamp ] && [ "$(stat -c %Y $stamp)" -ge "$(git log -1 --format=%ct -- Assets Packages ProjectSettings)" ] || stop "the build for $target is older than the last change of the game, build again without --only-pack"; done
fi

# ---------- build ----------
if [ -n "$build" ]; then
  mkdir -p "$root/Logs"; for target in Windows Linux; do # Linux last: the editor stays at the system it built for last
    echo "Building $version for $target ..."; log=$root/Logs/build-$target.log
    "$unity" -batchmode -quit -projectPath "$root" -buildTarget "$([ $target = Windows ] && echo Win64 || echo Linux64)" -executeMethod HearthAndDominion.Editor.GameBuild.$target -logFile "$log" || { grep -E "^BUILD|error CS|Shader error" "$log" | sort -u | head >&2; stop "the build for $target failed, see $log"; }
    grep "^BUILD" "$log" | tail -1
  done
  [ -z "$(git status --porcelain --untracked-files=no)" ] || [ -z "$publish" ] || stop "building has changed files of the project: $(git status --porcelain --untracked-files=no | head -3)"
fi

# ---------- pack ----------
# without the symbols Unity puts beside a build, and without the name of whoever built it
[ -f Builds/Linux/HearthAndDominion.x86_64 ] && [ -f Builds/Windows/HearthAndDominion.exe ] || stop "there is no finished build for both systems in Builds"
cmp -s Builds/Linux/HearthAndDominion_Data/stamp.txt Builds/Windows/HearthAndDominion_Data/stamp.txt || stop "the two builds come from different files, so their players could not meet: build again without --only-pack"
rm -rf "$out"; mkdir -p "$out/files"; for target in Windows Linux; do
  to=$out/files/$target/$name; mkdir -p "$to"; (cd Builds/$target && tar -cf - --exclude='*_BackUpThisFolder_ButDontShipItWithYourGame' --exclude='*_DoNotShip' --exclude='*_BurstDebugInformation*' .) | tar -xf - -C "$to"; cp Tools/start-$target.txt "$to/How to start.txt"
  mkdir "$to/Licenses"; cp LICENSE "$to/Licenses/Code (MIT).txt"; cp LICENSE-ASSETS.txt "$to/Licenses/Models, pictures, music and sounds (CC BY 4.0).txt"; cp concept-art/source/sounds/CREDITS.txt "$to/Licenses/Credits.txt"
  for font in LiberationSans LinuxLibertine; do cp Assets/UI/Fonts/$font-LICENSE.txt "$to/Licenses/Font $font.txt"; done # the fonts may only be passed on together with their license
done
sed -i 's/\r*$/\r/' "$out/files/Windows/$name/How to start.txt" "$out/files/Windows/$name/Licenses/"*.txt
found=$(grep -rlaF -e "$HOME/" "$out/files" || true); [ -z "$found" ] || stop "these files name a folder of this computer, and with it whoever built them: $found"
tar -C "$out/files/Linux" --owner=0 --group=0 --numeric-owner --sort=name -czf "$out/$name-Linux.tar.gz" "$name"
(cd "$out/files/Windows" && zip -q -X -r -9 "$out/$name-Windows.zip" "$name"); rm -rf "$out/files"
(cd "$out" && sha256sum "$name-Windows.zip" "$name-Linux.tar.gz" > SHA256SUMS.txt); ls -lh "$out" | awk 'NR>1 {print $5, $9}'

# ---------- publish ----------
[ -n "$publish" ] || { echo "Packed in $out. Tools/release.sh --only-pack --publish puts it on GitHub."; exit 0; }
gh release create "$tag" --target "$commit" --title "Hearth & Dominion $version" --notes-file Tools/release-notes.md "$out/$name-Windows.zip" "$out/$name-Linux.tar.gz" "$out/SHA256SUMS.txt"
