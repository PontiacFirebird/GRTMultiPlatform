#!/bin/sh
# Unblock GRTMultiPlatform (macOS).
# macOS blocks programs downloaded from the internet that Apple hasn't notarised, and this one isn't.
# This script clears that block (the com.apple.quarantine mark) from this GRTMultiPlatform folder only.
# It changes no macOS setting and needs no password.
# How to use it: open Terminal, drag this file onto the Terminal window, then press Return.
# Do this once for each new version you download. README.txt has the same steps by hand.

dir=$(cd "$(dirname "$0")" && pwd -P) || exit 1
if [ ! -d "$dir/GRTMultiPlatform.app" ]; then
  echo "This file has to stay in the GRTMultiPlatform folder, next to GRTMultiPlatform.app."
  exit 1
fi
xattr -dr com.apple.quarantine "$dir" 2>/dev/null
if xattr -lr "$dir" 2>/dev/null | grep -q 'com\.apple\.quarantine'; then
  echo "Some files in $dir are still blocked."
  echo "Move the GRTMultiPlatform folder to your Documents or Applications folder and try again,"
  echo "or do the steps in README.txt."
  exit 1
fi
echo "Done: GRTMultiPlatform is unblocked. You can now double-click GRTMultiPlatform.app."
