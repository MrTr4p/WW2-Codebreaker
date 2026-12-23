"""Shared private-display input helpers for the padding-oracle tutorial and checks."""
from pathlib import Path
import subprocess
import sys
import time


def paste_code(text, display, press, key):
    """Paste through X11 clipboard and real Ctrl+A / Ctrl+V editor input."""
    owner = subprocess.Popen([sys.executable, str(Path(__file__).with_name('x11_clipboard.py')), display],
                             stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    try:
        owner.stdin.write(text.encode()); owner.stdin.close()
        if owner.stdout.readline().strip() != b'READY':
            raise RuntimeError('Private test clipboard failed to initialize')
        key('Control_L', True); press('a'); key('Control_L', False)
        key('Control_L', True); press('v'); key('Control_L', False)
        time.sleep(.6)
    finally:
        owner.terminate(); owner.wait(timeout=5)


def completed_script(workspace):
    template = (workspace / 'scripts/methods.py').read_text()
    return template.replace('return original ^ guess  # TODO: include the desired padding',
                            'return original ^ guess ^ padding').replace(
        'BLOCKS = []  # Choose ciphertext blocks 1 through len(blocks)-1',
        'BLOCKS = list(range(1, len(blocks)))')
