#!/usr/bin/env bash
set -euo pipefail

if ! command -v dotnet >/dev/null 2>&1; then
    install_dir="$HOME/.dotnet"
    curl --fail --silent --show-error --location https://dot.net/v1/dotnet-install.sh --output /tmp/dotnet-install.sh
    bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$install_dir"
    export PATH="$install_dir:$PATH"
fi

dotnet publish NICVD.QueueingModel.Web/NICVD.QueueingModel.Web.csproj \
    --configuration Release \
    --output publish
