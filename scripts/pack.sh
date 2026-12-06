#!/usr/bin/env bash
# Packs the Bastion Unity package into a .tgz tarball ready for submission
# to the Unity Asset Store or local import via "Add package from tarball".
#
# Usage:
#   bash scripts/pack.sh              # outputs to dist/
#   bash scripts/pack.sh --out /tmp   # custom output directory
#
# Requirements: Node.js / npm (npm pack does the heavy lifting).
# The resulting file is com.coderold.bastion-<version>.tgz.

set -euo pipefail

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PACKAGE_DIR="$REPO_ROOT/Packages/com.coderold.bastion"
OUT_DIR="$REPO_ROOT/dist"

# Parse --out argument
while [[ $# -gt 0 ]]; do
  case "$1" in
    --out) OUT_DIR="$2"; shift 2 ;;
    *) echo "Unknown argument: $1"; exit 1 ;;
  esac
done

mkdir -p "$OUT_DIR"

# Read version from package.json
VERSION=$(node -p "require('$PACKAGE_DIR/package.json').version")
EXPECTED="com.coderold.bastion-${VERSION}.tgz"

echo "Packing com.coderold.bastion@${VERSION} ..."
echo "  Source : $PACKAGE_DIR"
echo "  Output : $OUT_DIR/$EXPECTED"
echo ""

# npm pack produces the tarball in the current directory, then we move it.
cd "$PACKAGE_DIR"
npm pack --pack-destination "$OUT_DIR" > /dev/null

OUTFILE="$OUT_DIR/$EXPECTED"

if [[ ! -f "$OUTFILE" ]]; then
  echo "ERROR: expected tarball not found at $OUTFILE"
  exit 1
fi

SIZE=$(du -sh "$OUTFILE" | cut -f1)
echo "Done."
echo ""
echo "  $OUTFILE  ($SIZE)"
echo ""
echo "Next steps:"
echo "  1. Validate: import via Unity Package Manager > Add package from tarball"
echo "  2. Run the manual test checklist: Packages/com.coderold.bastion/Samples~/ManualTestChecklist.md"
echo "  3. Upload to the Asset Store publisher portal (see PUBLISHING.md)"
