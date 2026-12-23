#!/usr/bin/env python3
"""Exercise randomized discovery, actual Python decryption and dispatch on private Xvfb."""
import os
from pathlib import Path
import re
import time

ROOT = Path(__file__).resolve().parents[1]
os.environ.setdefault("CODEBREAKER_TEST_PLAYER", str(ROOT / "Builds/VariedTraffic/Codebreaker.x86_64"))
os.environ.setdefault("CODEBREAKER_TEST_DISPLAY", ":96")
os.environ["CODEBREAKER_TEST_RANDOM_SESSIONS"] = "1"
os.environ["CODEBREAKER_TEST_CIPHER"] = "caesar"
from modeled_playthrough import main


def run(**game):
    state, until, press, touch = (game[n] for n in ("state", "until", "press", "touch"))
    desktop, command, capture, click, look = (game[n] for n in ("desktop_touch", "command", "capture", "click", "look"))
    workspace = game["workspace"]
    click(800, 780); look(0)
    lead = (workspace / "listening-lead.txt").read_text()
    address = re.search(r"Monitor (10\.44\.0\.\d+)", lead).group(1)
    touch("Plug", 0); touch("Outlet", 0); touch("PowerSwitch", 0)
    time.sleep(3)
    capture("varied-01-desktop-lead")
    command("briefing")
    assert address in state()["receiverOutput"]
    command("net connect " + address); command("sniff")
    until(lambda: state()["envelopes"] >= 2)
    desktop("Menu", 0); desktop("Packets", 0)
    capture("varied-02-passive-discovery")
    assert state()["captured"] == 0
    metadata = sorted((workspace / "captures").glob("tunnel_*.meta.txt"))[0].read_text()
    source = re.search(r"FROM IP: (10\.44\.0\.\d+)", metadata).group(1)
    destination = re.search(r"TO IP: (10\.44\.0\.\d+)", metadata).group(1)
    assert source == address and source != destination
    desktop("CaptureToggle", 0)
    press("Escape"); time.sleep(.8)
    look(-43); touch("Handle", 1); look(0); touch("Bay", 1)
    touch("Plug", 1); touch("Outlet", 1); touch("PowerSwitch", 1)
    time.sleep(3)
    command(f"net connect {source} {destination}")
    command("tunnel trust " + source); command("tunnel trust " + destination)
    command(f"mitm {source} {destination}")

    def find_order():
        for path in sorted((workspace / "captures").glob("intercept_*.txt")):
            if ".meta." in path.name:
                continue
            encrypted = path.read_text().strip()
            for shift in range(26):
                plain = "".join(chr(65 + (ord(c) - 65 - shift) % 26) if "A" <= c <= "Z" else c for c in encrypted)
                if re.search(r"\. (ATTACK|DEFEND) .+? AT \d{4}\.", plain) and not any(
                    reply in plain for reply in ("ORDER RECEIVED.", "INSTRUCTIONS CONFIRMED.", "READ BACK FOLLOWS.", "ACKNOWLEDGED.")
                ):
                    return path, shift, plain
        return None

    until(lambda: find_order() is not None, timeout=50)
    path, shift, plain = find_order()
    command("sniff stop")
    command(f"cp captures/{path.name} captures/selected.txt")
    desktop("Menu", 1); desktop("Scripts", 1); desktop("CaesarTemplate", 1)
    # Edit the visible draft: a shell edit would be overwritten by its cached copy.
    game["key"]("Control_L", True); press("Home"); game["key"]("Control_L", False)
    for _ in range(3): press("Down")
    press("End")
    for _ in range(4): press("BackSpace")
    game["type_text"](str(shift))
    capture("varied-03-python-code")
    desktop("RunPython", 1)
    until(lambda: state()["transmitterRunning"])
    until(lambda: not state()["transmitterRunning"], timeout=45)
    assert (workspace / "notes/decrypted.txt").read_text().strip() == plain
    assert state()["verification"] == "Verified", state()
    capture("varied-04-python-verified")
    press("Escape"); time.sleep(.8); touch("Dispatch")
    names = ["Westhaven HQ", "Alder Bridge", "East Ridge", "North Depot", "Falcon Command Post", "Ironport",
             "Oakfield", "Rivergate", "Stoneford", "Ashbury", "Pinecrest", "Millhaven", "Greywick", "Southbank", "Elmstead", "Kingscross"]
    attack = ". ATTACK " in plain
    target = next(name for name in names if name.upper() == re.search(r"ATTACK (.+?) AT \d{4}", plain).group(1)) if attack else next(
        name for name in names[2:6] if name.upper() not in plain)

    def choose(y, index):
        click(1000, y); press("Home")
        for _ in range(index): press("Down")
        press("Return")

    choose(289, 1); choose(421, 0 if attack else 1); choose(553, names.index(target))
    until(lambda: state()["reportReady"])
    capture("varied-05-ready-dispatch")
    click(1209, 652)
    until(lambda: state()["lastSessionReason"] == "ReportAccepted")
    capture("varied-06-accepted")
    until(lambda: state()["sessionNumber"] == 2 and not state()["missionBriefing"])
    assert not state()["relay"]
    assert (workspace / "listening-lead.txt").read_text().startswith("SESSION 2")
    assert "SESSION 2 / LISTENING LEAD" in state()["transmitterOutput"]
    capture("varied-07-next-lead")
    print(f"RANDOM_TRAFFIC_UI_OK: {source} -> {destination}; real Python; accepted {target} dispatch; fresh session lead.", flush=True)


if __name__ == "__main__":
    main(scenario=run)
