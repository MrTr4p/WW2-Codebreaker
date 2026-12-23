#!/usr/bin/env python3
"""Record the first-session tutorial from real game input, or check its CRT player.

Uses modeled_playthrough's private Xvfb display; never controls the user's desktop.
Build first, then run: python3 Tools/training_film.py
Check the finished player: python3 Tools/training_film.py --check
Development dependencies: ffmpeg, Xvfb, libXtst and Pillow.
"""
import json
from array import array
import os
from pathlib import Path
import subprocess
import sys
import time
import wave

ROOT = Path(__file__).resolve().parents[1]
BASENAME = "first-session"
os.environ.setdefault("CODEBREAKER_TEST_PLAYER", str(ROOT / "Builds/TenMethods/Codebreaker.x86_64"))
os.environ.setdefault("CODEBREAKER_TEST_DISPLAY", ":95")
os.environ.setdefault("CODEBREAKER_TEST_CIPHER", "aes")
os.environ.setdefault("CODEBREAKER_TEST_GRAPHICS", "vulkan")
from modeled_playthrough import main, DISPLAY, WIDTH, HEIGHT, LOGS


def record(**game):
    state, until, press = (game[n] for n in ("state", "until", "press"))
    touch, desktop, click, look = (game[n] for n in ("touch", "desktop_touch", "click", "look"))
    command, capture = game["command"], game["capture"]
    return_to_desk = game["return_to_desk"]
    output = ROOT / "Assets/StreamingAssets/Training"
    output.mkdir(parents=True, exist_ok=True)
    destination = output / (BASENAME + ".webm")
    take = LOGS / (BASENAME + "-take.webm")
    manifest = {"chapters": [], "captions": []}
    log = (LOGS / "training-encoder.log").open("w")
    encoder = subprocess.Popen([
        "ffmpeg", "-hide_banner", "-loglevel", "warning", "-y",
        "-f", "x11grab", "-draw_mouse", "1", "-framerate", "60",
        "-video_size", f"{WIDTH}x{HEIGHT}", "-i", DISPLAY + ".0",
        "-vf", "scale=1280:720", "-c:v", "libvpx", "-deadline", "realtime",
        "-cpu-used", "6", "-threads", "4", "-b:v", "4000k", "-crf", "8", "-an", str(take),
    ], stdin=subprocess.PIPE, stdout=subprocess.DEVNULL, stderr=log)
    started = time.monotonic()

    def caption(text):
        manifest["captions"].append({"at": round(time.monotonic() - started, 3), "text": text})
        print("CAPTION:", text, flush=True)

    def chapter(title, text):
        manifest["chapters"].append({"at": round(time.monotonic() - started, 3), "title": title})
        caption(text)

    try:
        chapter("Your mission", "Training example: protect 12 cities, decode the enemy order, and capture all 4 strongholds to win.")
        click(800, 780); look(22); touch("Map")
        time.sleep(6)
        caption("Green pins are friendly cities. A decoded ATTACK tells you which city to reinforce.")
        time.sleep(5)
        return_to_desk(); look(0)

        chapter("Connect the power", "Click R-01's loose black plug, then its bay outlet. Flip the metal switch to boot.")
        touch("Plug", 0); time.sleep(1.5); touch("Outlet", 0); time.sleep(1.5)
        touch("PowerSwitch", 0); time.sleep(3)
        assert state()["receiverPower"]
        caption("The CRT is clickable. Use its desktop icons or Start menu; Esc leans back into the room.")
        time.sleep(5)

        chapter("Listen on R-01", "Open Bash. net scan lists the simulated hosts; connect to FALCON at 10.44.0.10.")
        command("net scan"); time.sleep(2); command("net connect 10.44.0.10")
        caption("sniff starts recording and the session countdown. R-01 reveals encrypted metadata, not the order.")
        command("sniff")
        until(lambda: state()["envelopes"] > 0)
        desktop("Menu", 0); desktop("Packets", 0); time.sleep(5)
        caption("Power is shared: each PC uses 1 unit; a recorder uses 7. Stop R-01 before recording on T-02.")
        desktop("CaptureToggle", 0)
        assert not state()["listening"]
        time.sleep(3); return_to_desk()

        chapter("Install T-02", "Look left with A. Lift T-02 by its handle, turn back with D, and place it in an empty bay.")
        look(-43); time.sleep(2); touch("Handle", 1); look(0); touch("Bay", 1)
        time.sleep(2)
        caption("Connect T-02's plug to its own outlet, then switch it on. Each computer keeps its own apps.")
        touch("Plug", 1); touch("Outlet", 1); touch("PowerSwitch", 1); time.sleep(3)

        chapter("Capture the inner cipher", "In T-02 Bash, connect to FALCON. This training network grants access to authorize both endpoints.")
        command("net connect 10.44.0.10")
        caption("Authorize FALCON, then WOLF: tunnel trust 10.44.0.10 and tunnel trust 10.44.0.20.")
        command("tunnel trust 10.44.0.10"); command("tunnel trust 10.44.0.20")
        caption("mitm 10.44.0.10 10.44.0.20 starts the trusted proxy and captures future inner-cipher messages.")
        command("mitm 10.44.0.10 10.44.0.20")
        until(lambda: state()["captured"] > 0, timeout=48)
        desktop("Menu", 1); desktop("Packets", 1); time.sleep(4)
        caption("Stop recording to release its 7 power units. Saved intercepts remain available for analysis.")
        desktop("CaptureToggle", 1); time.sleep(3)
        desktop("Menu", 1); desktop("Bash", 1)
        caption("Keep the proxy installed and stop recording. The vulnerable endpoint must remain reachable for padding probes.")
        time.sleep(4)
        return_to_desk()

        chapter("Probe CBC padding", "Open the AES bench. The key is hidden; the endpoint leaks only whether forged messages have valid padding.")
        touch("Cipher"); until(lambda: state()["focus"] == "Cipher")
        click(1379, 155); until(lambda: state()["benchTool"] == "aes")
        click(1080, 832); time.sleep(8); click(1220, 761)
        caption("Start with block one, byte fifteen, and force padding 01. Change the previous block, which is the IV here.")
        click(840, 452); until(lambda: state()['oracleInspector'])
        time.sleep(7)
        click(300, 604); until(lambda: state()['oracleRawResponse'] == 'INVALID PADDING')
        time.sleep(4)
        original = bytes.fromhex((game['workspace'] / 'captures/selected.txt').read_text().split(':')[1])
        click(1375, 545); game['key']('Control_L', True); press('a'); game['key']('Control_L', False)
        game['type_text'](format(original[15] ^ game['expected'].encode()[15] ^ 1, '02x'))
        click(300, 604); until(lambda: state()['oracleRawResponse'] == 'VALID PADDING')
        time.sleep(5)
        click(1250, 750); until(lambda: not state()['oracleInspector'])
        click(840, 490); until(lambda: state()['oracleHistory'])
        time.sleep(6)
        click(1250, 750); until(lambda: not state()['oracleHistory'])
        click(160, 524); game['key']('Control_L', True); press('a'); game['key']('Control_L', False)
        game["type_text"]('ff'); click(340, 524)
        until(lambda: 'INVALID PADDING' in state()["oracleResponse"])
        time.sleep(5)
        click(160, 524); game['key']('Control_L', True); press('a'); game['key']('Control_L', False)
        game["type_text"](format(game["expected"].encode()[15], '02x')); click(340, 524)
        until(lambda: state()["oracleValid"])
        time.sleep(5); click(620, 524)
        until(lambda: state()["oraclePosition"] == 14)
        caption("Confirm the response before keeping a byte. Then force 02 02 padding and work left through the block.")
        time.sleep(8)
        click(840, 490); until(lambda: state()['oracleHistory'])
        time.sleep(8); click(1250, 750)

        chapter("Script the attack", "Export the Python template. Complete the XOR formula and choose all ciphertext blocks to automate your probes.")
        click(500, 832)
        until(lambda: state()["focus"] == "Receiver")
        time.sleep(5)
        from oracle_inputs import paste_code, completed_script
        click(500, 350); paste_code(completed_script(game["workspace"]), DISPLAY, press, game['key'])
        time.sleep(6)
        caption("Run the attack: thirty seconds of computer time, plus one mission second for every 512 padding probes.")
        desktop('RunPython', 0)
        until(lambda: not state()['receiverRunning'], timeout=60)
        until(lambda: (game['workspace'] / 'notes/decrypted.txt').exists() and
              (game['workspace'] / 'notes/decrypted.txt').read_text().strip() == game['expected'])
        assert state()['oracleQueries'] > 1000
        capture('oracle-tutorial-script-result'); time.sleep(8)
        return_to_desk(); touch("Cipher")
        click(300, 688); until(lambda: state()['benchReading'] == game['expected'])

        chapter("Verify your reading", "Copy trial reading to paper. Use Check my reading to verify your complete transcription.")
        click(1280, 750); until(lambda: state()["focus"] == "Analysis")
        time.sleep(4); click(465, 751); until(lambda: state()["verification"] == "Verified")
        time.sleep(5)
        caption("Use checked reading in dispatch attaches the verified command order. A draft check does not submit a report.")
        click(787, 751); until(lambda: state()["focus"] == "Report"); time.sleep(4)

        chapter("Send the dispatch", "For this example, choose 0600, Attack, and Alder Bridge. Your own order's time and destination will vary.")
        click(1000, 289); press("Home"); press("Down"); press("Return"); time.sleep(2)
        click(1000, 421); press("Home"); press("Return"); time.sleep(2)
        click(1000, 553); press("Home"); press("Down"); press("Return")
        until(lambda: state()["reportReady"])
        caption("Check all fields before stamping. A false report or an expired timer lets the enemy carry out its order.")
        time.sleep(5); capture("training-dispatch-ready")
        click(1209, 652)
        until(lambda: state()["lastSessionReason"] == "ReportAccepted")
        caption("REPORT ACCEPTED. Read the session result; the next session begins automatically after a short pause.")
        time.sleep(5)
        assert state()["friendlyCities"] == 12
    finally:
        encoder.communicate(b"q\n", timeout=45)
        log.close()
    if encoder.returncode:
        raise RuntimeError("Training video encoding failed; see Logs/training-encoder.log")
    take.replace(destination)
    (output / (BASENAME + ".source.json")).write_text(json.dumps(manifest, indent=2) + "\n")
    print("TRAINING FILM RECORDED:", destination, flush=True)


def check(**game):
    # FMOD may choose its own PulseAudio device rather than PULSE_SINK. Route
    # only this private test player's stream; never change the default sink.
    if os.environ.get("PULSE_SINK"):
        streams = json.loads(subprocess.check_output(["pactl", "-f", "json", "list", "sink-inputs"]))
        for stream in streams:
            if stream.get("properties", {}).get("application.process.id") == str(game["player_pid"]):
                subprocess.run(["pactl", "move-sink-input", str(stream["index"]), os.environ["PULSE_SINK"]], check=True)
    state, until, press = (game[n] for n in ("state", "until", "press"))
    touch, desktop, command = (game[n] for n in ("touch", "desktop_touch", "command"))
    return_to_desk = game["return_to_desk"]
    game["click"](800, 780); game["look"](0)
    touch("Plug", 0); touch("Outlet", 0); touch("PowerSwitch", 0)
    time.sleep(3)
    command("net connect 10.44.0.10"); command("sniff")
    until(lambda: state()["elapsed"] > .5)
    desktop("Menu", 0); desktop("Training", 0)
    until(lambda: state()["trainingReady"] and state()["trainingPlaying"], timeout=30)
    assert state()["receiverApp"] == "Training" and state()["powerUsed"] == 8
    assert state()["trainingDuration"] > 60
    assert abs(state()["trainingFrameRate"] - 60) < .05, "The tutorial still uses the old low-FPS footage"
    until(lambda: state()["trainingSpeaking"])
    assert state()["trainingSpeechSeconds"] > 3, "The full spoken instruction was not loaded"
    assert 0 < state()["trainingWordsShown"] < state()["trainingWordCount"]
    elapsed, film_time = state()["elapsed"], state()["trainingTime"]
    first_speech_time = state()["trainingSpeechTime"]
    monitor = os.environ.get("CODEBREAKER_TEST_AUDIO_MONITOR")
    if monitor:
        recording = LOGS / "commander-game-audio.wav"
        subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-f", "pulse", "-i", monitor,
                        "-t", "2", "-ac", "1", "-ar", "22050", "-c:a", "pcm_s16le", str(recording)], check=True)
        with wave.open(str(recording)) as audio:
            samples=array("h");samples.frombytes(audio.readframes(audio.getnframes()))
        assert max(abs(value) for value in samples)>3276, "Commander playback was not audible on the private test sink"
    else:
        time.sleep(2)
    assert state()["elapsed"] == elapsed, "Watching spent live session time"
    assert state()["trainingTime"] > film_time + .5, "Video did not advance"
    assert state()["trainingSpeechTime"] > first_speech_time + .8, "Speech restarted in word fragments instead of reading a continuous sentence"
    assert state()["trainingWordsShown"] > 2, "Words did not reveal progressively"
    game["capture"]("training-playing")
    desktop("TrainingExpand", 0); until(lambda: state()["trainingExpanded"])
    game["capture"]("training-expanded")
    game["click"](1365, 39); until(lambda: not state()["trainingExpanded"])
    assert state()["sessionState"] == "TRAINING / TIMER HELD"
    desktop("TrainingSpeed", 0); until(lambda: state()["trainingSpeed"] == 1)
    desktop("TrainingSpeed", 0); until(lambda: state()["trainingSpeed"] == .75)
    desktop("TrainingVoice", 0); until(lambda: state()["trainingMuted"])
    desktop("TrainingVoice", 0); until(lambda: not state()["trainingMuted"])
    desktop("TrainingSeek", 0)
    until(lambda: abs(state()["trainingTime"] - state()["trainingDuration"] / 2) < 3)
    desktop("TrainingPlay", 0); until(lambda: not state()["trainingPlaying"])
    paused = state()["trainingTime"]; spoken = state()["trainingSpeechTime"]; shown = state()["trainingWordsShown"]; time.sleep(1)
    assert abs(state()["trainingTime"] - paused) < .15
    assert abs(state()["trainingSpeechTime"] - spoken) < .15
    assert state()["trainingWordsShown"] == shown
    desktop("TrainingChapters", 0)
    desktop("TrainingChapter:5", 0)
    until(lambda: state()["trainingChapter"] == 5 and state()["trainingPlaying"])
    game["capture"]("training-chapter-analysis")
    desktop("TrainingNext", 0); until(lambda: state()["trainingChapter"] == 6)
    desktop("TrainingPrevious", 0); until(lambda: state()["trainingChapter"] == 5)
    before = state()["trainingHolds"]
    desktop("TrainingReplay", 0); until(lambda: state()["trainingTime"] < 3)
    until(lambda: state()["trainingHolds"] > before, timeout=15)
    assert state()["elapsed"] == elapsed, "A dialogue hold spent mission time"
    desktop("TrainingReplay", 0); until(lambda: state()["trainingDialogue"] == 0)
    press("Return"); until(lambda: state()["trainingWordsShown"] == state()["trainingWordCount"])
    press("Return"); until(lambda: state()["trainingDialogue"] == 1)
    press("space"); until(lambda: not state()["trainingPlaying"])
    press("space"); until(lambda: state()["trainingPlaying"])
    desktop("Close", 0); until(lambda: state()["sessionState"] == "SESSION ACTIVE")
    time.sleep(1); assert state()["elapsed"] > elapsed
    return_to_desk(); touch("Clock")
    until(lambda: state()["sessionState"] == "SESSION PAUSED")
    touch("Screen", 0); time.sleep(.8); desktop("Training", 0)
    until(lambda: state()["sessionState"] == "TRAINING / TIMER HELD")
    desktop("Close", 0)
    until(lambda: state()["sessionState"] == "SESSION PAUSED")
    return_to_desk(); touch("Clock"); touch("Screen", 0)
    time.sleep(.8); desktop("Training", 0)
    until(lambda: state()["sessionState"] == "TRAINING / TIMER HELD")
    return_to_desk(); until(lambda: state()["sessionState"] == "SESSION ACTIVE")
    touch("Screen", 0)
    until(lambda: state()["sessionState"] == "TRAINING / TIMER HELD")
    press("F2"); until(lambda: state()["focus"] == "Analysis" and state()["sessionState"] == "SESSION ACTIVE")
    return_to_desk()
    game["look"](-43); touch("Handle", 1); game["look"](0); touch("Bay", 1)
    touch("Plug", 1); touch("Outlet", 1); touch("PowerSwitch", 1); time.sleep(3)
    desktop("Training", 1)
    until(lambda: state()["transmitterApp"] == "Training" and state()["trainingReady"] and state()["trainingPlaying"])
    game["capture"]("training-on-t02")
    assert state()["sessionState"] == "TRAINING / TIMER HELD"
    desktop("Close", 1); until(lambda: state()["sessionState"] == "SESSION ACTIVE")
    print("TRAINING FILM CHECKS PASSED: AES-CBC playback on both CRTs and in expanded view, 60 FPS source, complete spoken instructions, word reveal, reading holds, voice toggle, expanded view, pace, seeking, pause, replay, chapters, keyboard, power and live-clock protection.", flush=True)


if __name__ == "__main__":
    main(scenario=check if "--check" in sys.argv else record)
