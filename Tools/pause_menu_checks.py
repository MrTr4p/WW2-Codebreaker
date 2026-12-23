#!/usr/bin/env python3
"""Check the padding-oracle pause menu with real input on a private Xvfb display."""
import os
from pathlib import Path
import time

ROOT = Path(__file__).resolve().parents[1]
os.environ.setdefault("CODEBREAKER_TEST_PLAYER", str(ROOT / "Builds/PaddingOraclePause/Codebreaker.x86_64"))
os.environ.setdefault("CODEBREAKER_TEST_CIPHER", "aes")

from modeled_playthrough import main


def run(*, workspace, state, until, press, touch, desktop_touch, type_text,
        capture, click, command, key, look, move, **_):
    def pause():
        press("Escape")
        until(lambda: state()["pauseMenu"] and state()["paused"])

    def resume():
        press("Escape")
        until(lambda: not state()["pauseMenu"])

    def desk():
        pause()
        click(800, 482)
        until(lambda: not state()["pauseMenu"] and state()["focus"] == "Room")
        time.sleep(.9)

    def frozen(fields, seconds=2):
        before = state()
        time.sleep(seconds)
        after = state()
        for field in fields:
            assert after[field] == before[field], (field, before[field], after[field])

    assert state()["missionCipher"] == "Aes", state()["missionCipher"]
    look(0)
    # A held Escape must open just once, including keyboard auto-repeat.
    key("Escape", True)
    time.sleep(1.3)
    assert state()["pauseMenu"] and state()["paused"]
    key("Escape", False)
    time.sleep(.3)
    capture("pause-menu")
    yaw = state()["yaw"]
    key("d", True)
    time.sleep(.7)
    key("d", False)
    press("F2")
    click(300, 700)  # Outside the panel must not reach the room.
    assert state()["yaw"] == yaw and state()["focus"] == "Room"
    frozen(("elapsed", "yaw", "receiverPower", "transmitterPower", "captured"))
    click(800, 614)
    until(lambda: state()["quitConfirmation"])
    capture("pause-quit-confirmation")
    press("Escape")
    until(lambda: not state()["quitConfirmation"])
    assert state()["pauseMenu"]
    click(800, 416)
    until(lambda: not state()["pauseMenu"])
    assert not state()["paused"]

    touch("Clock")
    until(lambda: state()["paused"])
    pause()
    resume()
    assert state()["paused"], "Resume must preserve an already paused wall clock"
    touch("Clock")
    until(lambda: not state()["paused"])

    touch("Plug", 0)
    pause()
    assert state()["plugHeld"] == 0
    resume()
    assert state()["plugHeld"] == 0, "Resume must preserve carried equipment"
    touch("Outlet", 0)
    touch("PowerSwitch", 0)
    time.sleep(2.4)
    if state()["focus"] != "Receiver":
        touch("Screen", 0)
    command("net connect 10.44.0.10")
    command("sniff")
    until(lambda: state()["listening"] and state()["elapsed"] > 1)
    until(lambda: state()["envelopes"] > 0, timeout=20)
    type_text("draft")
    pause()
    frozen(("elapsed", "envelopes", "captured", "receiverInput", "receiverOutput"), 3)
    type_text("zz")
    press("Return")
    assert state()["receiverInput"] == "draft", "Menu input leaked into Bash"
    resume()
    assert state()["focus"] == "Receiver" and state()["receiverInput"] == "draft"
    until(lambda: state()["elapsed"] > 2)
    key("Control_L", True)
    press("c")
    key("Control_L", False)
    command("sniff stop")
    desk()

    press("F1")
    until(lambda: state()["focus"] == "Manual")
    pause()
    resume()
    assert state()["focus"] == "Manual"
    desk()
    press("F2")
    until(lambda: state()["focus"] == "Analysis" and state()["bookReady"])
    pause()
    frozen(("elapsed", "bookLift", "bookMethod", "bookInput"))
    press("Right")
    resume()
    assert state()["focus"] == "Analysis"
    desk()
    touch("Dispatch")
    click(1000, 289)
    until(lambda: state()["reportDropdown"] == 0)
    pause()
    press("Down")
    press("Return")
    assert state()["reportData"] == "" and state()["reportDropdown"] == 0
    resume()
    assert state()["focus"] == "Report" and state()["reportDropdown"] == 0
    desk()
    touch("Cipher")
    pause()
    frozen(("elapsed", "oracleQueries", "benchTool", "benchShift"))
    resume()
    assert state()["focus"] == "Cipher"
    desk()

    touch("Screen", 0)
    desktop_touch("Menu", 0)
    desktop_touch("Training", 0)
    until(lambda: state()["trainingReady"] and state()["trainingPlaying"], timeout=30)
    press("f")
    until(lambda: state()["trainingExpanded"])
    pause()
    # Allow the decoder to finish any frame already in flight.
    time.sleep(.6)
    frozen(("elapsed", "trainingTime", "trainingWordsShown", "trainingSpeechTime"))
    assert not state()["trainingPlaying"]
    capture("pause-training")
    resume()
    assert state()["trainingExpanded"] and state()["trainingPlaying"] and state()["paused"]
    press("space")
    until(lambda: not state()["trainingPlaying"])
    pause()
    resume()
    assert not state()["trainingPlaying"], "Resume must preserve a manually paused film"
    desk()
    assert not state()["paused"], "Leaving training must restore the operation clock"

    touch("Screen", 0)
    desktop_touch("Menu", 0)
    desktop_touch("Bash", 0)
    command("python3 -c 'open(\"notes/pause-check.txt\",\"w\").write(\"ok\")'")
    until(lambda: state()["receiverScriptElapsed"] > 1)
    pause()
    frozen(("elapsed", "receiverScriptElapsed", "powerUsed"), 3)
    capture("pause-python-timer")
    resume()
    until(lambda: (workspace / "notes/pause-check.txt").exists(), timeout=55)
    assert (workspace / "notes/pause-check.txt").read_text() == "ok"
    until(lambda: not state()["receiverRunning"])
    print("PAUSE MENU CHECKS PASSED: AES build, held Esc, modal input, resume/desk/quit, "
          "prior clock state, carrying, live capture, paper/dropdown/bench views, "
          "training playback and Python computation timer.", flush=True)


if __name__ == "__main__":
    main(run)
