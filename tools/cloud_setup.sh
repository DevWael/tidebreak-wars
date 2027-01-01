#!/bin/sh
# Makes a new Linux computer ready to build, test and photograph the game: .NET 10, Godot 4.8 (.NET version) and a
# software Vulkan driver. Needs root. Running it again only builds. Afterwards, in every shell: . /opt/tidebreak/env.sh
#   tools/cloud_setup.sh [FOLDER]      the folder for the programs, /opt/tidebreak without a word
set -eu
to=${1:-/opt/tidebreak}
here=$(cd "$(dirname "$0")/.." && pwd)
name=Godot_v4.8-stable_mono_linux_x86_64
from=https://github.com/godotengine/godot/releases/download/4.8-stable
mkdir -p "$to"
if [ ! -x "$to/dotnet/dotnet" ]; then
    curl -sSfL --retry 3 https://dot.net/v1/dotnet-install.sh -o "$to/dotnet-install.sh"
    bash "$to/dotnet-install.sh" --channel 10.0 --install-dir "$to/dotnet" > /dev/null
fi
if [ ! -d "$to/$name" ]; then
    curl -sSfL --retry 3 -o "$to/$name.zip" "$from/$name.zip"
    (cd "$to" && curl -sSfL --retry 3 "$from/SHA512-SUMS.txt" | grep " $name.zip\$" | sha512sum -c - && unzip -q "$name.zip" && rm "$name.zip")
fi
if [ ! -e /usr/share/vulkan/icd.d/lvp_icd.json ] || ! command -v xvfb-run > /dev/null; then
    apt-get update -qq || true
    apt-get install -y -qq mesa-vulkan-drivers libvulkan1 xvfb > /dev/null
fi
cat > "$to/env.sh" <<X
export DOTNET_ROOT=$to/dotnet PATH=$to/dotnet:\$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export GODOT=$to/$name/Godot_v4.8-stable_mono_linux.x86_64 VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
X
. "$to/env.sh"
dotnet build "$here/game/TidebreakWars.csproj" 2>&1 | grep -E " error |rror\(s\)"
"$here/tools/fresh_shaders.sh"
timeout 1800 "$GODOT" --headless --path "$here/game" --import > "$to/import.txt" 2>&1 || { tail -5 "$to/import.txt"; exit 1; }
echo "Ready. In every shell first: . $to/env.sh"
