#!/bin/bash
# Stores the long-lived Claude token for the Mac's unattended jobs (GMP's issue watcher tools/issue-watch/watch.sh,
# GMP Web's tools/sync/sync.sh, tools/status-report/bug_list.py) in ~/.config/gmp/claude-token (0600, the token alone
# on one line), without showing it, then checks it with one short call. Those jobs export it as
# CLAUDE_CODE_OAUTH_TOKEN when the file is there, so they no longer depend on the Mac's own sign-in (which ends on a
# fixed date). Run it in your own terminal, not through Claude, so the token never lands in a transcript:
#   claude setup-token          # prints a long-lived token for your Claude account
#   tools/claude-token.sh       # paste it when asked
#   tools/claude-token.sh --check   # only the check, with the stored token
# To go back to the Mac's own sign-in: rm ~/.config/gmp/claude-token
set -u
F="$HOME/.config/gmp/claude-token"
if [ "${1:-}" != --check ]; then
  [ -t 0 ] || { echo "Run this in a real Terminal window (not through Claude's ! or a pipe): it needs to read your paste." >&2; exit 1; }
  printf 'Paste the token from claude setup-token (it is not shown), then press Enter: ' >&2
  IFS= read -rs T; echo >&2
  # a token copied from a wrapped terminal line can arrive as several lines: take what follows at once too
  while IFS= read -rs -t 1 more; do T="$T$more"; done
  # drop bracketed-paste markers, spaces and line breaks, and a leading NAME= or "export NAME=" copied along with it
  T=$(printf '%s' "$T" | LC_ALL=C tr -d '[:space:][:cntrl:]"'"'")
  T=${T//\[200~/}; T=${T//\[201~/}; T=${T#export}; T=${T##*=}
  case "$T" in
    sk-ant-?*) ;;
    "") echo "Nothing was pasted; nothing was changed. Copy the whole line starting with sk-ant- and try again." >&2; exit 1 ;;
    *) echo "Got ${#T} characters starting with \"$(printf '%s' "$T" | cut -c1-3)\", not sk-ant-; nothing was changed." >&2
       echo "Copy only the token line from claude setup-token (it starts with sk-ant-) and try again." >&2; exit 1 ;;
  esac
  mkdir -p "$(dirname "$F")" && chmod 700 "$(dirname "$F")" || exit 1
  tmp=$(umask 077; mktemp "$F.XXXXXX") || exit 1
  printf '%s\n' "$T" > "$tmp" && chmod 600 "$tmp" && mv -f "$tmp" "$F" || { rm -f "$tmp"; exit 1; }
  unset T
  echo "Token stored in $F." >&2
fi
[ -s "$F" ] || { echo "No token stored ($F); run tools/claude-token.sh first." >&2; exit 1; }
echo "Checking it (one short call)..." >&2
out=$(cd /tmp && CLAUDE_CODE_OAUTH_TOKEN=$(head -1 "$F") claude -p "Reply with the word ok and nothing else." \
  --model claude-haiku-5-5 --tools "" --strict-mcp-config --setting-sources "" --no-session-persistence < /dev/null 2>&1)
case "$out" in
  *[Oo][Kk]*) echo "Works: the unattended jobs will use it." >&2 ;;
  *) echo "The check failed; the jobs would fail with it too. Claude said:" >&2; printf '%s\n' "$out" | head -5 >&2; exit 1 ;;
esac
