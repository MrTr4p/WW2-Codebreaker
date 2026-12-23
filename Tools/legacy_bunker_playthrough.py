#!/usr/bin/env python3
"""Exercise the built Linux player's mouse/keyboard flow on a private X display.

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

        capture("00-bunker")
        assert state()["nearby"] == "" and not state()["stationOpen"]
        press("e")  # No remote interaction.
        assert not state()["stationOpen"]
        # Move out of the entrance and into the central aisle.
        move_to(0, 1.8)
        move_to(-4.1, 2.55)
        assert state()["nearby"] == "Network"
        key("w", True)
        time.sleep(1)
        key("w", False)
        time.sleep(0.3)
        assert state()["y"] < 3.1, "Operator walked through the network desk"
        move_to(-4.1, 2.55)
        capture("01-at-network-desk")
        press("e")
        time.sleep(0.3)
        assert state()["stationOpen"]
        before = state()
        capture("01-start")
        click(500, 587)
        type_text("net scan")
        press("Return")
        time.sleep(0.4)
        type_text("net connect command")
        press("Return")
        time.sleep(0.5)
        capture("02-link")
        assert not (workspace / "captures/selected.txt").exists(), "Connection must not capture before relay insertion"
        assert abs(state()["x"] - before["x"]) < 0.05, "Typing moved the operator"
        # Function keys cannot bypass the physical stations.
        press("F3")
        assert state()["station"] == "Network"
        press("Escape")
        move_to(-4.1, 1.8)
        move_to(3.55, 2.85)
        press("e")
        time.sleep(0.3)
        assert state()["patchOpen"]
        drag((560, 327), (1025, 481))  # Deliberately ground FALCON.
        drag((560, 404), (1025, 404))
        click(897, 594)  # Tune to 74.3 kHz / green band.
        key("space", True)
        time.sleep(1.5)
        key("space", False)
        assert not state()["calibrated"], "Wrong patch circuit locked"
        capture("02-bad-patch")
        drag((560, 327), (1025, 327))
        capture("02-patch-ready")
        key("space", True)
        time.sleep(1.5)
        key("space", False)
        time.sleep(0.3)
        assert state()["calibrated"] and state()["stationOpen"]
        click(500, 587)
        type_text("mitm supply wolf")
        press("Return")
        time.sleep(0.3)
        assert not state()["relay"], "Wrong correspondent pair accepted"
        type_text("mitm falcon wolf")
        press("Return")
        time.sleep(13)
        capture("03-intercept")
        assert (workspace / "captures/selected.txt").exists(), "MITM failed to capture"
        packets = list((workspace / "captures").glob("intercept_*.meta.txt"))
        assert any("FROM: WOLF" in p.read_text() for p in packets), "Reverse conversation not captured"
        press("Escape")
        move_to(7.45, 0.95)
        assert state()["nearby"] == "Printer"
        capture("03-teleprinter")
        press("e")
        time.sleep(0.3)
        assert state()["collected"] >= 2
        capture("03-carrying-dispatch")
        move_to(0, 0.95)
        move_to(-5.4, -1.05)
        press("e")
        time.sleep(0.3)
        assert state()["station"] == "Cipher" and state()["stationOpen"]
        capture("04-cipher-unsolved")
        cipher = (workspace / "captures/selected.txt").read_text().strip()
        shift = (ord(cipher[0]) - ord(EXPECTED[0])) % 26
        # Turn the actual on-screen dial. No game state injection.
        for _ in range(shift):
            click(981, 407)
        capture("05-cipher-solved")
        click(916, 270)  # Python/Bash on the CRT
        click(859, 440)  # Save and run
        time.sleep(2)
        click(500, 587)
        type_text("python3 scripts/crack.py | grep ATTACK | sed 's/^KEY [0-9]*: //' > notes/decrypted.txt")
        press("Return")
        time.sleep(2)
        notes = workspace / "notes/decrypted.txt"
        assert notes.exists() and notes.read_text().strip() == EXPECTED, "Real Python/Bash failed to recover order"
        capture("06-python")
        if os.environ.get("CODEBREAKER_TEST_PACK_NOTES") == "1":
            click(675, 440)  # Pack Python's saved plaintext directly.
        else:
            click(914, 270)  # Return to cipher dial.
            click(820, 585)  # Pack dial transcript and return to world.
        time.sleep(0.3)
        assert state()["dispatchReady"] and not state()["stationOpen"]
        capture("06-deliver-transcription")
        move_to(-5.4, 0.2)
        move_to(5.5, -1.3)
        press("e")
        time.sleep(0.3)
        assert state()["station"] == "Command" and state()["stationOpen"]
        assert notes.read_text().strip() == EXPECTED, "Cipher dial differs from Python result"
        click(300, 319)
        click(300, 476)  # Data: 0630
        click(300, 410)
        click(300, 453)  # Action: Attack
        click(300, 501)
        click(300, 544)  # Destination: Alder Bridge
        click(360, 585)  # Incorrect time must be returned
        capture("07-report-returned")
        assessment = workspace / "notes/assessment.txt"
        assert assessment.read_text().startswith("RETURNED"), "Incorrect time was not rejected"
        click(300, 319)
        click(300, 400)  # Data: 0600
        capture("08-evaluate")
        click(360, 585)
        time.sleep(0.8)
        capture("09-outcome")
        assert assessment.read_text().startswith("ACCEPTED\nSuccess\n"), "Corrected assessment did not produce victory"
        print("UI INPUT CHECKS PASSED: movement/collision -> CLI link -> wrong/correct cable patch and carrier lock -> MITM both directions -> collect/carry -> cipher dial and Python -> deliver -> returned/corrected assessment -> victory.")
        print(f"Inspect outcome screenshot: {LOGS / f'ui-{WIDTH}x{HEIGHT}-09-outcome.png'}")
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
