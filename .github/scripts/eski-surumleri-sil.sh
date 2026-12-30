#!/usr/bin/env bash
# Bir uygulama ailesinin eski GitHub sürümlerini (release + etiket) siler, yalnızca KEEP kalır.
# Kullanım: eski-surumleri-sil.sh '<etiket-regex>' <KEEP-etiketi>
# Örnek:    eski-surumleri-sil.sh '^ev-ekrani-v[0-9]' ev-ekrani-v0.2.45
# GH_TOKEN (contents: write) gerekir. KEEP sürümü yoksa hiçbir şey silinmez.
set -euo pipefail
DESEN="$1"
KEEP="$2"
REPO="${GITHUB_REPOSITORY:-gokhangeo/centik}"

etiketler="$(gh api "repos/${REPO}/releases?per_page=100" --paginate --jq '.[] | select(.draft == false) | .tag_name')"
if ! grep -qxF "$KEEP" <<<"$etiketler"; then
  echo "Yeni sürüm ($KEEP) bulunamadı; güvenlik için eski sürümler silinmedi."
  exit 0
fi
eskiler="$(grep -E "$DESEN" <<<"$etiketler" | grep -vxF "$KEEP" || true)"
[ -z "$eskiler" ] && { echo "Silinecek eski sürüm yok. Kalan: $KEEP"; exit 0; }
while read -r t; do
  echo "Eski sürüm siliniyor: $t"
  gh release delete "$t" --repo "$REPO" --yes --cleanup-tag || echo "Silinemedi: $t"
done <<<"$eskiler"
echo "Kalan: $KEEP"
