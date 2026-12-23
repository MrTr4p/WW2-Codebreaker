#!/usr/bin/env python3
"""Exercise the modeled office, removable hardware and independent computers with real mouse/keyboard input.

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
DISPLAY = os.environ.get("CODEBREAKER_TEST_DISPLAY", ":94")
LOGS = Path(os.environ.get("CODEBREAKER_TEST_LOGS", str(ROOT / "Logs"))).resolve()
PLAYER = Path(os.environ.get("CODEBREAKER_TEST_PLAYER", str(ROOT / "Builds/LiveTraffic/Codebreaker.x86_64"))).resolve()
CIPHER = os.environ.get("CODEBREAKER_TEST_CIPHER", "caesar")
EXPECTED = (
    "FALCON TO WOLF. ATTACK ALDER BRIDGE AT 0600. ADVANCE FROM EAST RIDGE. "
    "HOLD THE CROSSING."
)


def main(scenario=None):
    if Path(f"/tmp/.X{DISPLAY.lstrip(':')}-lock").exists():
        raise RuntimeError(f"Private test display {DISPLAY} is already in use.")
    LOGS.mkdir(parents=True, exist_ok=True)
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
            time.sleep(0.12)
            key(name, False)
            time.sleep(0.12)

        def type_text(text):
            for char in text:
                shift = char.isupper() or char in '~!@#$%^&*()_+{}|:"<>?'
                if shift:
                    key("Shift_L", True)
                    time.sleep(0.2)
                key(char, True)
                time.sleep(0.12)
                key(char, False)
                if shift:
                    key("Shift_L", False)
                    time.sleep(0.15)
                time.sleep(0.12)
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
            time.sleep(.45)
            ImageGrab.grab(xdisplay=DISPLAY).save(LOGS / f"modeled-{WIDTH}x{HEIGHT}-{name}.png")

        env = dict(os.environ, DISPLAY=DISPLAY)
        env.pop("WAYLAND_DISPLAY", None)
        prior_workspaces = set((PLAYER.parent / "Workspace").glob("shift-*"))
        player = subprocess.Popen(
            [str(PLAYER), "-force-" + os.environ.get("CODEBREAKER_TEST_GRAPHICS", "glcore"), "-screen-fullscreen", "0",
             "-screen-width", str(WIDTH), "-screen-height", str(HEIGHT),
             "--codebreaker-input-test", "--codebreaker-cipher", CIPHER,
             *(["--codebreaker-random-sessions"] if os.environ.get("CODEBREAKER_TEST_RANDOM_SESSIONS")=="1" else []),
             *(["--codebreaker-live-traffic"] if os.environ.get("CODEBREAKER_TEST_TRAFFIC_ONLY")=="1" else []),
             "-logFile", str(LOGS / "codebreaker-modeled-input.log")],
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
        created = set((PLAYER.parent / "Workspace").glob("shift-*")) - prior_workspaces
        assert len(created) == 1, "Run UI checks without another player creating workspaces"
        workspace = created.pop()
        def state():
            for _ in range(20):
                try:
                    return json.loads((workspace / "input-state.json").read_text())
                except (FileNotFoundError, json.JSONDecodeError):
                    time.sleep(0.2)
            raise RuntimeError("Input telemetry did not arrive")

        def move_pixel(x, y):
            xtst.XTestFakeMotionEvent(display, 0, int(x), int(y), 0)
            x11.XFlush(display)
            time.sleep(.45)

        def look(yaw):
            move_pixel(WIDTH/2, HEIGHT*.75)
            # Software-rendered players can miss short key pulses under concurrent load.
            deadline=time.time()+20
            while abs(state()["yaw"]-yaw)>3:
                delta=yaw-state()["yaw"]
                direction="d" if delta>0 else "a"
                key(direction, True)
                time.sleep(min(.25, max(.035, abs(delta)/38)))
                key(direction, False)
                time.sleep(.15)
                assert time.time()<deadline, state()
            time.sleep(.8)

        def target(action, index=0):
            return next(t for t in state()["targets"] if t["action"]==action and t["index"]==index)

        def touch(action, index=0):
            t=target(action,index)
            assert t["visible"], (action,index,t,state()["yaw"])
            move_pixel(t["x"],t["y"])

            # Unity under Xvfb refreshes the absolute pointer on button events.
            click((t["x"]-OFFSET_X)/SCALE,(t["y"]-OFFSET_Y)/SCALE)
            time.sleep(.35)
            print("TOUCH",action,index,"=>",state()["hover"],state()["focus"],flush=True)
            move_pixel(WIDTH/2,HEIGHT*.75)

        def until(predicate, timeout=45):
            deadline=time.time()+timeout
            while not predicate() and time.time()<deadline:
                time.sleep(.15)
            assert predicate(), "Timed out waiting for game state"

        def return_to_desk():
            press("Escape")
            until(lambda: state()["pauseMenu"])
            click(800,482)
            until(lambda: not state()["pauseMenu"] and state()["focus"]=="Room")
            time.sleep(.8)

        def book_touch(action, index=0):
            until(lambda: state().get("bookReady", False), timeout=15)
            before=state()
            t=next(t for t in before["bookTargets"] if t["action"]==action and t["index"]==index)
            click((t["x"]-OFFSET_X)/SCALE,(t["y"]-OFFSET_Y)/SCALE)
            if action=="Tab":
                until(lambda: state().get("bookMethod")==index and state().get("bookReady", False), timeout=15)
            elif action in ("Next","Previous"):
                until(lambda: state().get("bookPacket")!=before.get("bookPacket"), timeout=15)
            elif action=="PaperMethod":
                until(lambda: state().get("paperMethod")==index, timeout=15)
            elif action=="PaperCopy":
                until(lambda: state().get("paperDraftIndex")!=before.get("paperDraftIndex"), timeout=15)
            elif action=="PaperApply":
                until(lambda: state().get("bookInput")=="", timeout=15)
            elif action in ("Notes","PaperNotes","PaperKey","PaperPattern","PaperGuess"):
                field={"Notes":"notes","PaperNotes":"notes","PaperKey":"key","PaperPattern":"pattern","PaperGuess":"guess"}[action]
                until(lambda: state().get("bookInput")==field, timeout=15)

        def desktop_touch(action, index=0, disabled=False):
            # Job completion precedes the next CRT redraw; wait for its controls too.
            until(lambda: any(t["action"]==action and t["index"]==index and t["enabled"] != disabled
                              for t in state().get("desktopTargets",[])), timeout=12)
            t=next(t for t in reversed(state()["desktopTargets"]) if t["action"]==action and t["index"]==index)
            assert t["enabled"] != disabled, (action,t)
            click((t["x"]-OFFSET_X)/SCALE,(t["y"]-OFFSET_Y)/SCALE)
            time.sleep(.25)

        def command(text):
            index=0 if state()["focus"]=="Receiver" else 1
            field="receiverApp" if index==0 else "transmitterApp"
            if state()[field]=="Desktop":
                desktop_touch("Bash",index)
            assert state()[field]=="Bash", "A different app owns this computer"
            type_text(text)
            press("Return")
            time.sleep(.4)

        def configure_test_shift():
            for path in sorted((workspace/"captures").glob("intercept_*.txt")):
                if ".meta." in path.name:
                    continue
                text=path.read_text().strip()
                for shift in range(26):
                    decoded="".join(chr((ord(c)-65-shift)%26+65) if "A"<=c<="Z" else c for c in text)
                    if decoded==EXPECTED:
                        command(f"cp captures/{path.name} captures/selected.txt")
                        command(f"sed -i 's/SHIFT = None/SHIFT = {shift}/' scripts/crack.py")
                        return
            raise AssertionError("No captured attack order available for the test")

        def check_report():
            touch("Dispatch")
            assert state()["focus"]=="Report"
            assert all(state()[field]=="" for field in ("reportData","reportAction","reportDestination"))
            capture("report-01-empty")
            click(500,289)
            until(lambda: state()["reportDropdown"]==0)
            capture("report-02-data-menu")
            press("Escape")
            until(lambda: state()["reportDropdown"]==-1)
            assert state()["focus"]=="Report" and state()["reportData"]==""
            click(500,289)
            until(lambda: state()["reportDropdown"]==0)
            click(500,453)  # 0630
            until(lambda: state()["reportData"]=="0630")
            click(500,421)
            until(lambda: state()["reportDropdown"]==1)
            press("Home")
            press("Return")  # Attack, using the keyboard
            until(lambda: state()["reportAction"]=="Attack")
            click(500,553)
            until(lambda: state()["reportDropdown"]==2)
            capture("report-03-destination-menu")
            click(300,700)  # Close without selecting or submitting.
            until(lambda: state()["reportDropdown"]==-1)
            assert state()["reportDestination"]=="" and state()["outcome"]=="Active"
            click(500,553)
            until(lambda: state()["reportDropdown"]==2)
            press("Home");press("Down");press("Return")  # Alder Bridge
            until(lambda: state()["reportDestination"]=="Alder Bridge")
            capture("dispatch-fields")
            assessment=workspace/"notes/assessment.txt"
            assert not state()["reportReady"] and state()["sessionNumber"]==1
            capture("report-04-invalid-draft")
            click(500,289)
            until(lambda: state()["reportDropdown"]==0)
            click(500,377)  # 0600
            until(lambda: state()["reportData"]=="0600")
            assert state()["reportAction"]=="Attack" and state()["reportDestination"]=="Alder Bridge"
            capture("report-05-corrected")
            click(1209,652)
            until(lambda: assessment.read_text().startswith("ACCEPTED\nActive\n"))
            capture("07-success")

        if scenario is not None:
            scenario(workspace=workspace, expected=EXPECTED, state=state, until=until, player_pid=player.pid,
                     press=press, touch=touch, desktop_touch=desktop_touch,
                     type_text=type_text, capture=capture, click=click,
                     command=command, key=key, look=look, move=move_pixel, return_to_desk=return_to_desk)
            return

        if os.environ.get("CODEBREAKER_TEST_TRAFFIC_ONLY")=="1":
            from traffic_playthrough_checks import run
            run(workspace,state,until,press,touch,desktop_touch,book_touch,type_text,capture,click,command,look)
            return

        if os.environ.get("CODEBREAKER_TEST_MAP_ONLY")=="1":
            click(800,780);look(22);touch("Map")
            until(lambda: len(state().get("mapPins",[]))==16)
            assert len({p["name"] for p in state()["mapPins"]})==16
            assert sum(p["owner"]=="Allied" for p in state()["mapPins"])==12
            for name in ("Falcon Command Post","North Depot","East Ridge","Ironport","Westhaven HQ","Kingscross"):
                pin=next(p for p in state()["mapPins"] if p["name"]==name)
                click((pin["x"]-OFFSET_X)/SCALE,(pin["y"]-OFFSET_Y)/SCALE)
                until(lambda: state()["mapSelected"]==name)
            capture("geographic-map-sixteen-cities")
            print("GEOGRAPHIC MAP INPUT CHECKS PASSED: sixteen city pins, ownership and selecting cities across the map.")
            return

        if os.environ.get("CODEBREAKER_TEST_REPORT_ONLY")=="1":
            click(800,780);look(-43);touch("Handle",1);look(0);touch("Bay",1)
            touch("Plug",1);touch("Outlet",1);touch("PowerSwitch",1)
            time.sleep(2.8)
            command("net connect 10.44.0.10")
            command("tunnel trust 10.44.0.10")
            command("tunnel trust 10.44.0.20")
            command("mitm 10.44.0.10 10.44.0.20")
            until(lambda: state()["captured"]>0,timeout=48)
            command("sniff stop")
            configure_test_shift()
            command("python3 scripts/crack.py")
            notes=workspace/"notes/decrypted.txt"
            until(lambda: notes.exists() and notes.read_text().strip()==EXPECTED)
            press("Escape");time.sleep(.8)
            check_report()
            print("REPORT INPUT CHECKS PASSED: real capture and Python decryption, three dropdowns, mouse/keyboard selection, Escape/outside dismissal, corrected draft and accepted dispatch.")
            return

        if any(os.environ.get(name)=="1" for name in ("CODEBREAKER_TEST_TEN_CIPHERS_ONLY","CODEBREAKER_TEST_SESSION_ONLY","CODEBREAKER_TEST_BENCH_ONLY","CODEBREAKER_TEST_ANALYST_ONLY","CODEBREAKER_TEST_WORKBENCH_ONLY","CODEBREAKER_TEST_CAMPAIGN_ONLY","CODEBREAKER_TEST_DESKTOP_ONLY")):
            # Focus this check on paper interactions. The normal playthrough covers
            # passive capture, rejected handshakes, power overloads and relocation.
            click(800,780);look(0)
            touch("Plug",0);touch("Outlet",0);touch("PowerSwitch",0)
            time.sleep(2.8)
            if os.environ.get("CODEBREAKER_TEST_TEN_CIPHERS_ONLY")=="1":
                return_to_desk()
            else:
                press("Escape");time.sleep(.8)
            look(-43);touch("Handle",1);look(0);touch("Bay",1)
            touch("Plug",1);touch("Outlet",1);touch("PowerSwitch",1)
            time.sleep(2.8)
            command("net connect 10.44.0.10")
            command("tunnel trust 10.44.0.10")
            command("tunnel trust 10.44.0.20")
            command("mitm 10.44.0.10 10.44.0.20")
            until(lambda: state()["captured"]>0,timeout=15)
            assert state()["proxyListening"] and state()["powerUsed"]==10
            if os.environ.get("CODEBREAKER_TEST_TEN_CIPHERS_ONLY")=="1":
                def draw(points):
                    for index,(x,y) in enumerate(points):
                        xtst.XTestFakeMotionEvent(display,0,int(OFFSET_X+x*SCALE),int(OFFSET_Y+y*SCALE),0)
                        if index==0:xtst.XTestFakeButtonEvent(display,1,1,0)
                        x11.XFlush(display);time.sleep(.09)
                    xtst.XTestFakeButtonEvent(display,1,0,0);x11.XFlush(display);time.sleep(.4)
                from ten_cipher_playthrough import run
                run(workspace,EXPECTED,state,until,press,touch,desktop_touch,type_text,capture,click,command,key,draw,return_to_desk)
                return
            if os.environ.get("CODEBREAKER_TEST_SESSION_ONLY")=="1":
                from session_playthrough_checks import run
                run(workspace,EXPECTED,state,until,press,touch,type_text,capture,click,key,command)
                return
            if os.environ.get("CODEBREAKER_TEST_BENCH_ONLY")=="1":
                from cipher_bench_checks import run
                run(workspace,EXPECTED,state,until,press,touch,desktop_touch,type_text,capture,click,command,key)
                return
            if os.environ.get("CODEBREAKER_TEST_ANALYST_ONLY")=="1":
                def scroll(x,y,direction):
                    move_pixel(OFFSET_X+x*SCALE,OFFSET_Y+y*SCALE)
                    button=5 if direction>0 else 4
                    xtst.XTestFakeButtonEvent(display,button,1,0)
                    xtst.XTestFakeButtonEvent(display,button,0,0)
                    x11.XFlush(display);time.sleep(.4)
                def draw(points):
                    for index,(x,y) in enumerate(points):
                        xtst.XTestFakeMotionEvent(display,0,int(OFFSET_X+x*SCALE),int(OFFSET_Y+y*SCALE),0)
                        if index==0:xtst.XTestFakeButtonEvent(display,1,1,0)
                        x11.XFlush(display);time.sleep(.08)
                    xtst.XTestFakeButtonEvent(display,1,0,0);x11.XFlush(display);time.sleep(.4)
                from analyst_desk_checks import run
                run(workspace,EXPECTED,state,until,press,touch,book_touch,desktop_touch,type_text,capture,click,command,key,draw,scroll)
                return
            if os.environ.get("CODEBREAKER_TEST_CAMPAIGN_ONLY")=="1" or os.environ.get("CODEBREAKER_TEST_DESKTOP_ONLY")=="1":
                from campaign_playthrough_checks import run
                run(workspace,EXPECTED,state,until,press,touch,book_touch,desktop_touch,type_text,capture,click,command,key)
                return
            from paper_workbench_checks import run
            run(workspace,CIPHER,EXPECTED,state,until,press,touch,book_touch,type_text,capture,click)
            return

        click(800,780)
        time.sleep(.5)
        capture("00-room")
        assert state()["receiverBay"]==0 and state()["transmitterBay"]==-1
        look(22)
        touch("Map")
        assert state()["focus"] == "Map"
        map_ips = state()["mapAddresses"]
        assert set(map_ips) == {"10.44.0.1", "10.44.0.10", "10.44.0.20", "10.44.0.30", "10.44.0.40", "10.44.0.254"}
        capture("network-address-map")
        press("Escape")
        time.sleep(.8)
        look(0)
        if os.environ.get("CODEBREAKER_TEST_NOTEBOOK_ONLY")=="1":
            touch("Analysis")
            assert state()["focus"]=="Analysis"
            until(lambda: state().get("bookReady", False), timeout=15)
            capture("book-00-empty")
            press("Escape")
            press("F2")  # Reverse a closing animation without duplicating or stranding the prop.
            until(lambda: state().get("bookReady", False), timeout=15)
            assert state()["focus"]=="Analysis"
            press("Escape")
            until(lambda: state().get("bookLift",0)==0, timeout=15)
        touch("Screen",0)
        assert not state()["receiverPower"] and state()["focus"]=="Room"
        touch("PowerSwitch",0)
        assert not state()["receiverPower"], "Unplugged switch supplied power"
        touch("Plug",0)
        assert state()["plugHeld"]==0
        touch("Outlet",0)
        assert state()["receiverPlug"]
        touch("PowerSwitch",0)
        time.sleep(2.8)
        assert state()["receiverPower"]
        assert state()["receiverApp"]=="Desktop" and not state()["receiverLocked"]
        # Power-on automatically leans into this physical CRT.
        assert state()["focus"]=="Receiver"
        command("net scan")
        assert all(address in state()["receiverOutput"] for address in map_ips)
        command("net connect 10.44.0.10")
        command("sniff")
        time.sleep(1)
        assert state()["listening"] and state()["powerUsed"] == 8
        command("touch notes/power-bypass")
        assert "Not enough power" in state()["receiverOutput"]
        assert not (workspace/"notes/power-bypass").exists()
        assert state()["powerUsed"] == 8
        capture("01-live-listener")
        until(lambda: state()["envelopes"] > 0)
        assert state()["captured"] == 0 and not (workspace/"captures/selected.txt").exists()
        assert "payload unavailable" in state()["receiverOutput"]
        press("Escape")
        time.sleep(.8)
        look(-43)
        touch("Handle",1)
        assert state()["carried"]==1
        press("Escape")
        time.sleep(.6)
        assert state()["carried"]==-1 and state()["transmitterBay"]==-1
        touch("Handle",1)
        look(0)
        capture("placement-guides")
        touch("Bay",1)
        assert state()["transmitterBay"]==1 and state()["carried"]==-1
        time.sleep(.6)
        capture("02-second-computer-installed")
        touch("Plug",1)
        touch("Outlet",2)
        assert not state()["transmitterPlug"] and state()["plugHeld"]==1, "Wrong bay outlet accepted"
        touch("Outlet",1)
        touch("PowerSwitch",1)
        time.sleep(2.8)
        assert state()["transmitterPower"] and state()["listening"]
        command("net connect 10.44.0.10")
        command("tunnel inspect")
        assert "REJECTED" in state()["transmitterOutput"]
        command("mitm 10.44.0.10 10.44.0.20")
        assert not state()["relay"] and state()["captured"] == 0
        assert "HANDSHAKE REJECTED" in state()["transmitterOutput"]
        capture("tunnel-01-handshake-rejected")
        command("tunnel trust 10.44.0.10")
        command("mitm 10.44.0.10 10.44.0.20")
        assert not state()["relay"], "One endpoint was enough to intercept"
        command("tunnel trust 10.44.0.20")
        assert state()["tunnelTrusted"] and not state()["relay"]
        command("mitm 10.44.0.10 10.44.0.20")
        assert not state()["relay"] and state()["powerUsed"] == 9
        assert "Not enough power" in state()["transmitterOutput"]
        capture("power-01-proxy-blocked")
        press("Escape")
        time.sleep(.8)
        touch("Screen",0)
        time.sleep(.8)
        command("sniff stop")
        assert not state()["listening"] and state()["powerUsed"] == 2
        press("Escape")
        time.sleep(.8)
        touch("Screen",1)
        time.sleep(.8)
        command("mitm 10.44.0.10 10.44.0.20")
        assert state()["powerUsed"] == 10 and state()["proxyListening"]
        until(lambda: state()["captured"] > 0, timeout=48)
        capture("tunnel-02-trusted-proxy")
        if os.environ.get("CODEBREAKER_TEST_NOTEBOOK_ONLY")=="1":
            press("Escape")
            time.sleep(.8)
            until(lambda: state().get("bookLift",0)==0, timeout=15)
            touch("Analysis")
            assert state()["focus"]=="Analysis" and state()["proxyListening"]
            until(lambda: state().get("bookReady", False), timeout=15)
            capture("book-01-evidence")
            book_touch("Possible")  # Pencil the current method as possible.
            book_touch("Notes")
            type_text("test all shifx")
            press("BackSpace")
            type_text("ts")
            press("Home")
            press("Right")
            press("End")
            note_path=workspace/"notes/cipher-notebook.json"
            until(lambda: note_path.exists() and "test all shifts" in note_path.read_text())
            saved=json.loads(note_path.read_text())["entries"]
            first=next(e for e in saved if e["methodId"]=="caesar")
            assert first["verdict"]==1 and first["reason"]=="test all shifts",first
            # Every reference is accessible through its physical index tab.
            book_touch("Tab", 1)
            capture("book-reference-1")
            book_touch("RuledOut")  # Cross out Vigenère for this intercept only.
            book_touch("Notes")
            type_text("working hypothesis")
            until(lambda: "working hypothesis" in note_path.read_text())
            saved=json.loads(note_path.read_text())["entries"]
            vigenere=next(e for e in saved if e["methodId"]=="vigenere" and e["packetId"]==first["packetId"])
            assert vigenere["verdict"]==2 and vigenere["reason"]=="working hypothesis"
            capture("book-02-crossed-out")
            # A later intercept must not inherit the first message's eliminations.
            until(lambda: state()["captured"]>=2,timeout=18)
            book_touch("Next")
            book_touch("Possible")
            until(lambda: any(e["methodId"]=="vigenere" and e["packetId"]!=first["packetId"] and e["verdict"]==1
                             for e in json.loads(note_path.read_text())["entries"]))
            saved=json.loads(note_path.read_text())["entries"]
            other=next(e for e in saved if e["methodId"]=="vigenere" and e["packetId"]!=first["packetId"])
            assert other["verdict"]==1 and other["reason"]==""
            book_touch("Previous")
            book_touch("Unexamined")  # Reconsider the first message: restore unexamined.
            until(lambda: any(e["methodId"]=="vigenere" and e["packetId"]==first["packetId"] and e["verdict"]==0
                             for e in json.loads(note_path.read_text())["entries"]))
            saved=json.loads(note_path.read_text())["entries"]
            original=next(e for e in saved if e["methodId"]=="vigenere" and e["packetId"]==first["packetId"])
            assert original["verdict"]==0 and original["reason"]=="working hypothesis"
            press("Escape")
            time.sleep(.8)
            until(lambda: state().get("bookLift",0)==0, timeout=15)
            touch("Analysis")
            assert state()["focus"]=="Analysis" and state()["proxyListening"]
            book_touch("Tab",0)
            capture("book-03-reopened-notes")
            # Taking the selected sheet to the existing wheel is still a physical paper action.
            book_touch("Bench")
            assert state()["focus"]=="Cipher" and state()["proxyListening"]
            press("Escape")
            time.sleep(.8)
            until(lambda: state().get("bookLift",0)==0, timeout=15)
            touch("Screen",1)
            command("sniff stop")
            command("echo fieldbook-session-alive")
            assert "fieldbook-session-alive" in state()["transmitterOutput"] and not state()["proxyListening"]
            print("ANALYST BOOK INPUT CHECKS PASSED: modeled book, empty state, Caesar and Vigenère references, measured evidence, pencil notes, per-intercept elimination/reconsideration, saved notes, reopen, cipher bench, uninterrupted receiver and Bash.")
            return
        before=state()["captured"]
        command("mitm hold")
        assert state()["relay"]
        deadline=time.time()+48
        while state()["held"]==0 and time.time()<deadline:
            time.sleep(.3)
        assert state()["held"]>0 and state()["captured"]>before and state()["proxyListening"], state()
        capture("03-holding-while-listening")
        # Wait for an attack order regardless of which direction arrived first.
        def captured_order():
            for path in sorted((workspace/"captures").glob("intercept_*.txt")):
                if path.name.endswith(".meta.txt"):
                    continue
                text=path.read_text().strip()
                for shift in range(26):
                    decoded="".join(chr((ord(c)-65-shift)%26+65) if "A"<=c<="Z" else c for c in text)
                    if decoded == EXPECTED:
                        return path
            return None
        until(lambda: captured_order() is not None, timeout=48)
        order_file=captured_order().name
        command("mitm forward")
        assert state()["held"] == 0 and state()["relay"]
        command("mitm stop")
        assert not state()["relay"] and not state()["proxyListening"] and state()["tunnelTrusted"]
        command("tunnel revoke 10.44.0.10")
        command("tunnel revoke 10.44.0.20")
        assert not state()["tunnelTrusted"] and state()["held"] == 0
        capture("tunnel-03-cleanup")
        command("echo transmitter-session")
        until(lambda: "transmitter-session\n[exit 0]" in state()["transmitterOutput"])
        assert state()["powerUsed"] == 2
        press("Escape")
        time.sleep(.8)
        touch("Screen",0)
        time.sleep(.8)
        command("sniff")
        assert state()["powerUsed"] == 9
        press("Escape")
        time.sleep(.8)
        touch("Handle",1)
        assert state()["carried"]==-1, "Connected computer was movable"
        touch("Plug",1)
        assert not state()["transmitterPower"] and not state()["transmitterPlug"]
        assert state()["listening"] and state()["held"]==0
        touch("Handle",1)
        assert state()["carried"]==1
        touch("Bay",2)
        assert state()["transmitterBay"]==2
        time.sleep(.6)
        look(22)
        capture("04-computer-relocated")
        touch("Plug",1)
        touch("Outlet",2)
        touch("PowerSwitch",1)
        time.sleep(2.8)
        assert state()["transmitterPower"] and state()["listening"], "Third bay power is inaccessible"
        press("Escape")
        time.sleep(.8)
        touch("Plug",1)
        touch("Handle",1)
        look(43)
        touch("Storage",0)
        assert state()["transmitterBay"]==-1 and state()["listening"]
        time.sleep(.6)
        capture("05-computer-removed")
        # Reinstall after storage; the listener never stopped.
        touch("Handle",1)
        look(0)
        touch("Bay",1)
        assert state()["transmitterBay"]==1 and not state()["transmitterPower"]
        time.sleep(.6)
        touch("Screen",0)
        time.sleep(.8)
        assert "net connect 10.44.0.10" in state()["receiverOutput"]
        command("sniff stop")
        command(f"cp captures/{order_file} captures/selected.txt")
        configure_test_shift()
        command("python3 scripts/crack.py")
        notes=workspace/"notes/decrypted.txt"
        until(lambda: notes.exists() and notes.read_text().strip()==EXPECTED)
        capture("06-bash-decryption")
        press("Escape")
        time.sleep(.8)
        check_report()
        if os.environ.get("CODEBREAKER_TEST_PAPER_ONLY")=="1":
            print("PAPER + BASH INPUT CHECKS PASSED: receiver plug and switch, real Python decryption, corrected draft and accepted stamped dispatch.")
        else:
            print("MODELED OFFICE + TUNNEL INPUT CHECKS PASSED: physical plugs/switches, removable computers, matching bay outlets, live listener during hold/unplug/relocation/storage, independent Bash, real Python decryption, corrected draft and accepted stamped dispatch.")

    except Exception:
        if display and player and player.poll() is None:
            capture("failure")
        raise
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
