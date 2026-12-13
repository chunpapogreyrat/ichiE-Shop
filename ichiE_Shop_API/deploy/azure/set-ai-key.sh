#!/usr/bin/env bash
# Bật / tắt trợ lý AI trong khung chat trên máy ảo Azure (bản Windows cho máy dev: scripts/docker/set-ai-key.ps1).
# Ghi ASSISTANT_API_KEY và ASSISTANT_MODEL vào ~/ichie/.env rồi tạo lại container core. Khóa nhập ẩn, không in ra màn hình.
#   bash ~/ichie/deploy/azure/set-ai-key.sh           hỏi khóa Gemini (miễn phí)
#   bash ~/ichie/deploy/azure/set-ai-key.sh haiku     dùng Claude (haiku | sonnet | opus)
#   bash ~/ichie/deploy/azure/set-ai-key.sh off       tắt AI, khung chat chỉ còn Zalo / Messenger
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
[ -f .env ] || { echo "Không thấy .env trong $PWD"; exit 1; }

choice="${1:-gemini}"
case "$choice" in
  gemini) name=Gemini; model='gemini-3.5-flash-lite,gemini-3.6-flash' ;;
  haiku|sonnet|opus) name=Claude; model="claude-$choice-5-5" ;;
  off) name= ;;
  *) echo "Chọn: gemini | haiku | sonnet | opus | off"; exit 1 ;;
esac

key=
if [ -n "$name" ]; then
  for attempt in 1 2 3; do
    read -rsp "Khóa $name API cho WEB THẬT (gõ hoặc dán sẽ không hiện): " key; echo
    key="$(printf '%s' "$key" | tr -d '[:space:]')"
    is_claude=no; [[ "$key" == sk-ant-* ]] && is_claude=yes
    if [[ ! "$key" =~ ^[A-Za-z0-9_.-]{20,}$ ]]; then echo "Khóa không đúng dạng (phải từ 20 ký tự). Thử lại."; key=
    elif [ "$name" = Claude ] && [ $is_claude = no ] || [ "$name" = Gemini ] && [ $is_claude = yes ]; then echo "Đây không phải khóa $name. Thử lại."; key=
    else break; fi
  done
  [ -n "$key" ] || { echo "Chưa đổi gì."; exit 1; }
fi

# Giữ nguyên mọi dòng khác, chỉ thay khóa và mô hình. Ghi ra file tạm rồi đổi tên để .env không bao giờ bị ghi dở.
umask 077
tmp="$(mktemp .env.XXXXXX)"; trap 'rm -f "$tmp"' EXIT
grep -vE '^[[:space:]]*(ASSISTANT_API_KEY|ANTHROPIC_API_KEY|ASSISTANT_MODEL)[[:space:]]*=|^# Trợ lý AI trong khung chat' .env > "$tmp"
if [ -n "$name" ]; then
  printf '%s\n' '# Trợ lý AI trong khung chat — ghi bởi deploy/azure/set-ai-key.sh (tắt: thêm off)' "ASSISTANT_API_KEY=$key" "ASSISTANT_MODEL=$model" >> "$tmp"
fi
key=
mv "$tmp" .env
if [ -n "$name" ]; then echo "Đã lưu khóa $name, dùng mô hình $model."; else echo "Đã bỏ khóa AI."; fi

[ "${NO_RESTART:-}" = 1 ] && exit 0
docker compose --profile public up -d --no-build --no-deps core
for _ in $(seq 1 60); do
  [ "$(docker inspect -f '{{.State.Health.Status}}' ichie-core-1)" = healthy ] && { echo "XONG. Web đã chạy lại."; exit 0; }
  sleep 2
done
echo "Core chưa sẵn sàng sau 2 phút, xem: docker logs ichie-core-1"; exit 1
