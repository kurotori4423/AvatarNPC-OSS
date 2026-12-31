#!/usr/bin/env bash
# VPM一覧の全バージョンについて、公開URLのZIPと記載されたSHA-256を照合する。
set -euo pipefail

archive=$(mktemp)
trap 'rm -f "$archive"' EXIT
entries=$(jq -er '.packages[].versions[] | [.version, .url, .zipSHA256] | @tsv' "$1")
while IFS=$'\t' read -r version url sha256; do
  echo "Checking $version: $url"
  curl --fail --silent --show-error --location --retry 3 --output "$archive" "$url"
  echo "$sha256  $archive" | sha256sum --check --quiet
done <<< "$entries"
echo "All package downloads match the listing."
