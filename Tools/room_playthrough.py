#!/usr/bin/env python3
"""Exercise the eye-level room and independent computers with real mouse/keyboard input.

Development-only dependencies: Xvfb, libXtst, Pillow.
Run from any directory: python3 Tools/ui_playthrough.py
Artifacts: Logs/ui-*.png. No input is sent to the user's desktop.
"""

import ctypes
import ctypes.util
import os
import json
from pathlib import Path
import subprocess
import time

from PIL import ImageGrab

ROOT = Path(__file__).resolve().parents[1]
WIDTH = int(os.environ.get("CODEBREAKER_TEST_WIDTH", "1600"))
HEIGHT = int(os.environ.get("CODEBREAKER_TEST_HEIGHT", "900"))
SCALE = min(WIDTH / 1600, HEIGHT / 900)
OFFSET_X = (WIDTH - 1600 * SCALE) / 2
OFFSET_Y = (HEIGHT - 900 * SCALE) / 2
DISPLAY = ":94"
LOGS = ROOT / "Logs"
PLAYER = ROOT / "Builds/Linux/Codebreaker.x86_64"
EXPECTED = (
    "FALCON TO WOLF. ATTACK ALDER BRIDGE AT 0600. ADVANCE FROM EAST RIDGE. "
    "HOLD THE CROSSING."
)


def main():
    if Path("/tmp/.X94-lock").exists():
        raise RuntimeError("Private test display :94 is already in use.")
    LOGS.mkdir(exist_ok=True)
    server = subprocess.Popen(
        ["Xvfb", DISPLAY, "-screen", "0", f"{WIDTH}x{HEIGHT}x24", "-nolisten", "tcp"],
        stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
    )
    player = None
    display = None
    try:
        time.sleep(0.6)
        x11 = ctypes.CDLL(ctypes.util.find_library("X11"))
        xtst = ctypes.CDLL(ctypes.util.find_library("Xtst"))
        x11.XOpenDisplay.argtypes = [ctypes.c_char_p]
        x11.XOpenDisplay.restype = ctypes.c_void_p
        x11.XStringToKeysym.argtypes = [ctypes.c_char_p]
        x11.XStringToKeysym.restype = ctypes.c_ulong
        x11.XKeysymToKeycode.argtypes = [ctypes.c_void_p, ctypes.c_ulong]
        x11.XKeysymToKeycode.restype = ctypes.c_uint
        x11.XFlush.argtypes = [ctypes.c_void_p]
        x11.XCloseDisplay.argtypes = [ctypes.c_void_p]
        x11.XDefaultRootWindow.argtypes = [ctypes.c_void_p]
        x11.XDefaultRootWindow.restype = ctypes.c_ulong
        x11.XQueryTree.argtypes = [
            ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(ctypes.c_ulong),
            ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.POINTER(ctypes.c_ulong)),
            ctypes.POINTER(ctypes.c_uint),
        ]
        x11.XFetchName.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(ctypes.c_char_p)]
        x11.XFree.argtypes = [ctypes.c_void_p]
        x11.XSetInputFocus.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_ulong]
        x11.XRaiseWindow.argtypes = [ctypes.c_void_p, ctypes.c_ulong]
        xtst.XTestFakeKeyEvent.argtypes = [ctypes.c_void_p, ctypes.c_uint, ctypes.c_int, ctypes.c_ulong]
        xtst.XTestFakeButtonEvent.argtypes = [ctypes.c_void_p, ctypes.c_uint, ctypes.c_int, ctypes.c_ulong]
        xtst.XTestFakeMotionEvent.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_ulong]
        display = x11.XOpenDisplay(DISPLAY.encode())
        if not display:
            raise RuntimeError("Could not open private display.")

        def key(name, down):
            symbol = ord(name) if len(name) == 1 else x11.XStringToKeysym(name.encode())
            code = x11.XKeysymToKeycode(display, symbol)
            xtst.XTestFakeKeyEvent(display, code, int(down), 0)
            x11.XFlush(display)

        def press(name):
            key(name, True)
            time.sleep(0.04)
            key(name, False)
            time.sleep(0.12)

        def type_text(text):
            for char in text:
                shift = char.isupper() or char in '~!@#$%^&*()_+{}|:"<>?'
                if shift:
                    key("Shift_L", True)
                    time.sleep(0.05)
                key(char, True)
                time.sleep(0.04)
                key(char, False)
                if shift:
                    key("Shift_L", False)
                    time.sleep(0.03)
                time.sleep(0.025)
            time.sleep(0.2)

        def click(x, y):
            xtst.XTestFakeMotionEvent(display, 0, int(OFFSET_X + x * SCALE), int(OFFSET_Y + y * SCALE), 0)
            xtst.XTestFakeButtonEvent(display, 1, 1, 0)
            x11.XFlush(display)
            time.sleep(0.07)
            xtst.XTestFakeButtonEvent(display, 1, 0, 0)
            x11.XFlush(display)
            time.sleep(0.3)

        def capture(name):
            ImageGrab.grab(xdisplay=DISPLAY).save(LOGS / f"ui-{WIDTH}x{HEIGHT}-{name}.png")

        env = dict(os.environ, DISPLAY=DISPLAY)
        env.pop("WAYLAND_DISPLAY", None)
        prior_workspaces = set((ROOT / "Builds/Linux/Workspace").glob("shift-*"))
        player = subprocess.Popen(
            [str(PLAYER), "-force-glcore", "-screen-fullscreen", "0",
             "-screen-width", str(WIDTH), "-screen-height", str(HEIGHT),
             "--codebreaker-input-test", "-logFile", str(LOGS / "codebreaker-ui-playthrough.log")],
            cwd=ROOT, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
        )
        time.sleep(6)
        root = x11.XDefaultRootWindow(display)
        root_return, parent = ctypes.c_ulong(), ctypes.c_ulong()
        children = ctypes.POINTER(ctypes.c_ulong)()
        child_count = ctypes.c_uint()
        x11.XQueryTree(display, root, ctypes.byref(root_return), ctypes.byref(parent),
                       ctypes.byref(children), ctypes.byref(child_count))
        found = False
        for i in range(child_count.value):
            name = ctypes.c_char_p()
            x11.XFetchName(display, children[i], ctypes.byref(name))
            if name.value and b"Codebreaker" in name.value:
                x11.XRaiseWindow(display, children[i])
                x11.XSetInputFocus(display, children[i], 2, 0)
                found = True
            if name:
                x11.XFree(name)
        x11.XFree(children)
        if not found:
            raise RuntimeError("Player window was not created.")
        x11.XFlush(display)
        time.sleep(0.6)
        created = set((ROOT / "Builds/Linux/Workspace").glob("shift-*")) - prior_workspaces
        assert len(created) == 1, "Run UI checks without another player creating workspaces"
        workspace = created.pop()
        def state():
            for _ in range(20):
                try:
                    return json.loads((workspace / "input-state.json").read_text())
                except (FileNotFoundError, json.JSONDecodeError):
                    time.sleep(0.05)
            raise RuntimeError("Input telemetry did not arrive")

        def move_to(x, y):
            assert state()["canWalk"], state()
            for axis, target, positive, negative in (("x", x, "d", "a"), ("y", y, "w", "s")):
                deadline = time.time() + 12
                while abs(state()[axis] - target) > 0.22:
                    current = state()[axis]
                    direction = positive if target > current else negative
                    key(direction, True)
                    time.sleep(min(0.14, max(0.04, abs(current - target) / 3.4)))
                    key(direction, False)
                    time.sleep(0.14)
                    if time.time() > deadline:
                        raise AssertionError(f"Cannot reach {x}, {y}: {state()}")
            time.sleep(0.2)

        def drag(a, b):
            xtst.XTestFakeMotionEvent(display, 0, int(OFFSET_X + a[0]*SCALE), int(OFFSET_Y + a[1]*SCALE), 0)
            xtst.XTestFakeButtonEvent(display, 1, 1, 0)
            x11.XFlush(display)
            time.sleep(0.12)
            for step in range(1, 11):
                x = a[0] + (b[0]-a[0])*step/10
                y = a[1] + (b[1]-a[1])*step/10
                xtst.XTestFakeMotionEvent(display, 0, int(OFFSET_X+x*SCALE), int(OFFSET_Y+y*SCALE), 0)
                x11.XFlush(display)
                time.sleep(0.04)
            xtst.XTestFakeButtonEvent(display, 1, 0, 0)
            x11.XFlush(display)
            time.sleep(0.3)

        if os.environ.get("CODEBREAKER_TEST_LAYOUT_ONLY") == "1":
            for point, expected in [((1470, 490), "Intercepts"), ((95, 520), "Cipher"),
                                    ((810, 610), "Report"), ((1190, 180), "Map"),
                                    ((150, 590), "Manual")]:
                click(*point)
                assert state()["focus"] == expected, (point, expected, state())
                press("Escape")
                time.sleep(.8)
            click(636, 483)
            time.sleep(3)
            type_text("echo alignment-check")
            press("Return")
            time.sleep(.5)
            assert "alignment-check\n[exit 0]" in state()["receiverOutput"], state()
            capture("layout-terminal")
            press("Escape")
            time.sleep(.8)
            click(1470, 490)
            assert state()["focus"] == "Intercepts", state()
            capture("layout-paper")
            print("LAYOUT INPUT CHECKS PASSED: five equipment hit areas, zoomed Bash input, printer after zoom and letterboxing.")
            return

        capture("00-room")
        assert not state()["receiverPower"] and not state()["transmitterPower"], state()
        click(460, 420)
        assert state()["focus"] == "Room", "A dark CRT must not power itself"
        click(636, 483)
        time.sleep(3)
        capture("01-receiver-booted")
        assert state()["receiverPower"] and not state()["transmitterPower"]
        type_text("net scan")
        press("Return")
        type_text("net connect command")
        press("Return")
        assert state()["receiverConnected"] and not state()["listening"], state()
        type_text("sniff")
        press("Return")
        time.sleep(3)
        assert state()["listening"] and state()["captured"] >= 1, state()
        capture("02-receiver-live")
        press("Escape")
        time.sleep(.8)
        click(1308, 483)
        time.sleep(3)
        assert state()["transmitterPower"] and state()["listening"]
        type_text("net connect command")
        press("Return")
        type_text("mitm supply wolf")
        press("Return")
        assert not state()["relay"], "Wrong endpoint pair was accepted"
        type_text("mitm falcon wolf")
        press("Return")
        assert state()["relay"] and state()["listening"]
        type_text("mitm hold")
        press("Return")
        before = state()["receiverCaptured"]
        # The next repeating order must be recorded by the receiver while held by the other computer.
        deadline = time.time() + 48
        while state()["held"] == 0 and time.time() < deadline:
            time.sleep(.3)
        assert state()["held"] > 0 and state()["receiverCaptured"] > before, state()
        capture("03-simultaneous-hold-and-listen")
        type_text("mitm forward")
        press("Return")
        assert state()["held"] == 0 and state()["listening"]
        type_text("echo transmitter-session")
        press("Return")
        time.sleep(.5)
        assert "transmitter-session" in state()["transmitterOutput"] and "[exit 0]" in state()["transmitterOutput"], state()
        press("Escape")
        time.sleep(.8)
        # Physical power loss on T-02 must not affect the receiver.
        click(1308, 483)
        time.sleep(.8)
        assert not state()["transmitterPower"] and state()["listening"] and state()["receiverConnected"], state()
        capture("04-receiver-with-transmitter-off")
        click(460, 420)
        time.sleep(1)
        assert "net scan" in state()["receiverOutput"], "Receiver scrollback lost on desk change"
        type_text("python3 scripts/crack.py | grep ATTACK | sed 's/^KEY [0-9]*: //' > notes/decrypted.txt")
        press("Return")
        time.sleep(1)
        notes = workspace / "notes/decrypted.txt"
        assert notes.exists() and notes.read_text().strip() == EXPECTED, "Real Bash/Python did not decrypt the intercept"
        capture("05-bash-decryption")
        press("Escape")
        time.sleep(.8)
        click(1470, 490)
        assert state()["focus"] == "Intercepts"
        capture("06-printed-intercepts")
        click(730, 385)
        assert state()["focus"] == "Cipher"
        cipher = (workspace / "captures/selected.txt").read_text().strip()
        shift = (ord(cipher[0]) - ord(EXPECTED[0])) % 26
        for _ in range(shift):
            press("Right")
        assert state()["cipherKey"] == shift
        capture("07-cipher-wheel")
        click(960, 500)
        assert state()["focus"] == "Report"
        assert notes.read_text().strip() == EXPECTED
        click(500, 289)
        click(500, 453)  # Data: 0630
        click(500, 421)
        click(500, 471)  # Action: Attack
        click(500, 553)
        click(500, 603)  # Destination: Alder Bridge
        click(1209, 652)
        time.sleep(.3)
        assessment = workspace / "notes/assessment.txt"
        assert assessment.read_text().startswith("RETURNED"), "Incorrect report was accepted"
        capture("08-report-returned")
        click(500, 289)
        click(500, 377)  # Data: 0600
        click(1209, 652)
        time.sleep(.5)
        assert assessment.read_text().startswith("ACCEPTED\nSuccess\n"), state()
        capture("09-command-reply")
        press("Escape")
        time.sleep(.8)
        click(1190, 180)
        capture("10-field-map")
        print("ROOM INPUT CHECKS PASSED: physical power -> independent receiver and transmitter -> background capture during held traffic -> transmitter off -> preserved shell -> real Python/Bash -> printed intercept -> cipher wheel -> rejected/corrected stamped dispatch -> victory.")
    finally:
        if player:
            player.terminate()
            try:
                player.wait(timeout=5)
            except subprocess.TimeoutExpired:
                player.kill()
                player.wait()
        if display:
            x11.XCloseDisplay(display)
        server.terminate()
        server.wait(timeout=5)


if __name__ == "__main__":
    main()
