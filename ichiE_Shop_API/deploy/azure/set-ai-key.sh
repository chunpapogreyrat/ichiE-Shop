#!/usr/bin/env bash
# Bật / tắt trợ lý AI trong khung chat trên máy ảo Azure (bản Windows cho máy dev: scripts/docker/set-ai-key.ps1).
# Hỏi khóa (chỉ hiện dấu *), thử khóa với Google / Anthropic, ghi ASSISTANT_API_KEY và ASSISTANT_MODEL vào ~/ichie/.env
# rồi tạo lại container core.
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
tmp=
tty_state=
cleanup() { [ -z "$tty_state" ] || stty "$tty_state"; [ -z "$tmp" ] || rm -f "$tmp"; }
trap cleanup EXIT

# Mỗi ký tự nhận được hiện một dấu *, để biết đã dán được và không dán thêm lần nữa.
read_key() {
  local c
  key=
  printf '%s' "$1"
  # Tắt hiện chữ suốt lúc nhập: để read -s tự bật/tắt từng ký tự thì khóa dán nhanh có thể lọt ra màn hình.
  if [ -t 0 ]; then tty_state="$(stty -g)"; stty -echo -icanon -iexten min 1 time 0; fi
  while IFS= read -rsn1 c && [ -n "$c" ]; do
    case "$c" in
      $'\x7f'|$'\b') if [ -n "$key" ]; then key="${key%?}"; printf '\b \b'; fi ;;
      [[:space:]]|[[:cntrl:]]) ;;
      *) key+="$c"; printf '*' ;;
    esac
  done
  if [ -n "$tty_state" ]; then stty "$tty_state"; tty_state=; fi
  printf '\nĐã nhận %s ký tự.\n' "${#key}"
}

# Liệt kê mô hình: không tốn lượt hỏi. Khóa đi qua stdin, không nằm trong danh sách tiến trình.
try_key() {
  local answer
  if [ "$name" = Gemini ]; then
    answer="$(printf 'x-goog-api-key: %s\n' "$key" | curl -s -m 20 -w '\n%{http_code}' -H @- "${GEMINI_CHECK_URL:-https://generativelanguage.googleapis.com/v1beta/models?pageSize=1}" || true)"
  else
    answer="$(printf 'x-api-key: %s\nanthropic-version: 2023-06-01\n' "$key" | curl -s -m 20 -w '\n%{http_code}' -H @- 'https://api.anthropic.com/v1/models?limit=1' || true)"
  fi
  if grep -qi 'location is not supported' <<< "$answer"; then echo region; else tail -n 1 <<< "$answer"; fi
}

if [ -n "$name" ]; then
  max=100; [ "$name" = Claude ] && max=200
  for attempt in 1 2 3; do
    read_key "Dán khóa $name cho WEB THẬT một lần rồi bấm Enter (chỉ hiện dấu *): "
    is_claude=no; [[ "$key" == sk-ant-* ]] && is_claude=yes
    if [ "${#key}" -gt "$max" ]; then echo "Dài quá, có vẻ khóa bị dán nhiều lần. Dán lại đúng MỘT lần."
    elif [[ ! "$key" =~ ^[A-Za-z0-9_.-]{20,}$ ]]; then echo "Khóa không đúng dạng (phải từ 20 ký tự). Thử lại."
    elif { [ "$name" = Claude ] && [ $is_claude = no ]; } || { [ "$name" = Gemini ] && [ $is_claude = yes ]; }; then echo "Đây không phải khóa $name. Thử lại."
    else
      status="$(try_key)"
      case "$status" in
        200) echo "Khóa dùng được."; break ;;
        region) echo "Khóa đúng, nhưng $name không phục vụ vùng đặt máy chủ này (Azure East Asia là Hồng Kông). Chưa đổi gì, xem docs/trien-khai.md §4.1j."; exit 1 ;;
        400|401|403) echo "$name không nhận khóa này (HTTP $status). Chép lại khóa rồi thử lại." ;;
        *) echo "Chưa kiểm tra được khóa (HTTP $status), vẫn lưu."; break ;;
      esac
    fi
    key=
  done
  [ -n "$key" ] || { echo "Chưa đổi gì."; exit 1; }
fi

# Giữ nguyên mọi dòng khác, chỉ thay khóa và mô hình. Ghi ra file tạm rồi đổi tên để .env không bao giờ bị ghi dở.
umask 077
tmp="$(mktemp .env.XXXXXX)"
grep -vE '^[[:space:]]*(ASSISTANT_API_KEY|ANTHROPIC_API_KEY|ASSISTANT_MODEL)[[:space:]]*=|^# Trợ lý AI trong khung chat' .env > "$tmp"
if [ -n "$name" ]; then
  printf '%s\n' '# Trợ lý AI trong khung chat — ghi bởi deploy/azure/set-ai-key.sh (tắt: thêm off)' "ASSISTANT_API_KEY=$key" "ASSISTANT_MODEL=$model" >> "$tmp"
fi
key=
mv "$tmp" .env; tmp=
if [ -n "$name" ]; then echo "Đã lưu khóa $name, dùng mô hình $model."; else echo "Đã bỏ khóa AI."; fi

[ "${NO_RESTART:-}" = 1 ] && exit 0
docker compose --profile public up -d --no-build --no-deps core
for _ in $(seq 1 60); do
  [ "$(docker inspect -f '{{.State.Health.Status}}' ichie-core-1)" = healthy ] && { echo "XONG. Web đã chạy lại."; exit 0; }
  sleep 2
done
echo "Core chưa sẵn sàng sau 2 phút, xem: docker logs ichie-core-1"; exit 1
