# ASCII + Latin-1 + every GB2312 character (Python's own codec table), one hex code point per line.
import sys
s = set(range(0x20, 0x7F)) | set(range(0xA0, 0x100))
for hi in range(0xA1, 0xF8):
    for lo in range(0xA1, 0xFF):
        try: s.add(ord(bytes([hi, lo]).decode('gb2312')))
        except UnicodeDecodeError: pass
sys.stdout.write('\n'.join(f'{c:04X}' for c in sorted(s)) + '\n')
