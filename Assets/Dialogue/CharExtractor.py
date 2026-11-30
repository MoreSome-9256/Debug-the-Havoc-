import re

with open("kaomoji.txt", "r", encoding="utf-8") as f:
    text = f.read()

# 过滤掉换行、回车、制表符，以及 Emoji 变体选择符 (\uFE0F) 和常见基础 Emoji 区块
filtered_chars = set()
for ch in text:
    cp = ord(ch)
    if ch in ("\n", "\r", "\t"):
        continue
    if cp == 0xFE0F or (0x1F300 <= cp <= 0x1FAFF) or (0x2600 <= cp <= 0x27BF):
        continue
    filtered_chars.add(ch)

# 排序后输出为纯字符文件（保留空格等有效字符）
result = "".join(sorted(filtered_chars, key=ord))
with open("kaomoji_chars.txt", "w", encoding="utf-8") as f:
    f.write(result)

print(f"提取完成，共 {len(filtered_chars)} 个唯一字符。")