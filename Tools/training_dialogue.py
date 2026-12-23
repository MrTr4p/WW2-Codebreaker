#!/usr/bin/env python3
"""Build Captain Ward's local narration and paced dialogue from the recorded take.

Run with the development environment's Python (kokoro-onnx 0.6.1):
  ~/.local/share/codebreaker-training-tools/venv/bin/python Tools/training_dialogue.py
Only generated WAVs are shipped. No synthesis model is needed to play.
"""
import hashlib
import json
import shutil
import subprocess
from pathlib import Path
from urllib.request import urlopen
import wave

import numpy as np
import onnxruntime as ort
import soundfile as sf
from kokoro_onnx import Kokoro

ROOT = Path(__file__).resolve().parents[1]
FILM = ROOT / "Assets/StreamingAssets/Training"
VOICE = ROOT / "Assets/Resources/Training/Voice"
MODEL_ROOT = Path.home() / ".local/share/codebreaker-training-tools/kokoro"
PROFILE = "michael-commander-spoken-170-v2"
TARGET_WORDS_PER_MINUTE = 170.4
MAX_TEMPO = 1.2
VOICE_EFFECTS = (
    "highpass=f=65,lowpass=f=7500,"
    "rubberband=pitch=0.89:formant=preserved:pitchq=quality,"
    "equalizer=f=145:t=q:w=0.9:g=3.5,equalizer=f=2300:t=q:w=1:g=2,"
    "acompressor=threshold=0.12:ratio=3:attack=5:release=90:makeup=1.4,"
    "aexciter=amount=1.6:drive=2.2:blend=0.45:freq=2600,"
    "asoftclip=type=tanh:threshold=0.9:output=0.95,alimiter=limit=0.88:level=false"
)


def load_voice():
    """Keep the development model on the main filesystem, outside the project."""
    MODEL_ROOT.mkdir(parents=True, exist_ok=True)
    for remote, local in (("onnx/model_quantized.onnx", "kokoro-q8.onnx"), ("voices/am_michael.bin", "am_michael.bin")):
        path = MODEL_ROOT / local
        if path.exists():continue
        temporary = path.with_suffix(path.suffix + ".part")
        with urlopen("https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX/resolve/main/" + remote, timeout=60) as response, temporary.open("wb") as out:
            shutil.copyfileobj(response, out)
        temporary.replace(path)
    if not (MODEL_ROOT / "voices.npz").exists():
        np.savez(MODEL_ROOT / "voices.npz", am_michael=np.fromfile(MODEL_ROOT / "am_michael.bin", dtype=np.float32).reshape(-1, 1, 256))
    options = ort.SessionOptions();options.intra_op_num_threads=4;options.inter_op_num_threads=1
    session = ort.InferenceSession(str(MODEL_ROOT / "kokoro-q8.onnx"), sess_options=options, providers=["CPUExecutionProvider"])
    return Kokoro.from_session(session,str(MODEL_ROOT / "voices.npz"))


def main():
    basename = "first-session"
    source = json.loads((FILM / (basename+".source.json")).read_text())
    cues = source["captions"]
    lines = []

    def add(at, text, callout="", spoken=None):
        assert len(text) <= 116, text
        lines.append({"at": round(at, 3), "text": text, "callout": callout, "spoken": spoken or text})

    def cue(index, text, callout="", spoken=None):
        add(cues[index]["at"], text, callout, spoken)

    cue(0, "Welcome, operator. I'm Captain Ward. We'll take this one step at a time.", "YOUR FIRST AES DISPATCH")
    add(cues[1]["at"] * .5, "Protect twelve friendly cities. Decode the enemy orders and capture all four enemy strongholds to win.", "12 FRIENDLY CITIES  /  4 ENEMY STRONGHOLDS")
    cue(1, "An ATTACK order names a friendly city in danger. Decode it, then send reinforcements there.", "ATTACK = REINFORCE THE NAMED FRIENDLY CITY")
    add((cues[1]["at"] + cues[2]["at"]) / 2, "A DEFEND order names guarded enemy positions. Capture an enemy stronghold they left undefended.", "DEFEND = CAPTURE AN UNGUARDED ENEMY STRONGHOLD")
    cue(2, "Start with receiver R-01. Pick up its loose black plug and click the outlet beside its bay.", "R-01: LOOSE PLUG  >  BAY OUTLET  >  METAL SWITCH", "Start with the receiver, R zero one. Pick up its loose black plug and click the outlet beside its bay.")
    cue(3, "Flip the metal switch to boot. Click the screen to use the computer. Escape brings you back to the desk.", "CLICK THE SCREEN  /  ESCAPE TO LEAN BACK")
    cue(4, "Read your session's listening lead first. Our practice target is Falcon; your lead may name another host.", "briefing  /  net scan  /  EXAMPLE: net connect 10.44.0.10")
    cue(5, "Type sniff to start recording. This also starts your mission timer, so keep an eye on the countdown.", "sniff")
    add((cues[5]["at"] + cues[6]["at"]) / 2, "The receiver records who is talking and when. Its encrypted envelopes do not reveal the enemy order.", "R-01 = ENCRYPTED METADATA ONLY")
    cue(6, "The desk shares ten power units. Stop this recorder before starting the recorder on the second computer.", "sniff stop")
    cue(7, "Look left with A. Lift T-02 by its handle. Turn back with D and place it in an empty desk bay.", "A / D: TURN  >  HANDLE: LIFT  >  EMPTY BAY: PLACE", "Look left with the A key. Lift T zero two by its handle. Turn back with the D key and place it in an empty desk bay.")
    cue(8, "Connect its plug to that bay's outlet, then switch it on. Both computers share your captured files.", "T-02: PLUG  >  ITS OWN OUTLET  >  METAL SWITCH")
    cue(9, "Use the packet addresses to choose T-02's pair. Our practice circuit runs between Falcon and Wolf.", "EXAMPLE: net connect 10.44.0.10 10.44.0.20", "Use the packet addresses to choose T zero two's pair. Our practice circuit runs between Falcon and Wolf.")
    cue(10, "Authorize both peers you identified in the traffic. In this example, they are Falcon and Wolf.", "tunnel trust 10.44.0.10  /  tunnel trust 10.44.0.20")
    cue(11, "Insert the trusted proxy for the two peers you identified. The command below is our practice circuit.", "EXAMPLE: mitm 10.44.0.10 10.44.0.20")
    add(cues[11]["at"] + 12, "Watch for orders on that circuit. The proxy exposes cipher text; you must still decode the message.", "WAIT FOR NEW TRAFFIC  /  WATCH PACKET CAPTURE")
    cue(12, "Once an order is saved, stop recording. Your intercept stays available, and seven power units are freed.", "sniff stop")
    cue(13, "Keep the proxy installed, but stop recording. Our padding probes need the vulnerable endpoint online.", "PROXY INSTALLED  /  RECORDING STOPPED  /  NO KEY EXPORTED")
    cue(14, "This modern training lab stays offline. Open the CBC bench to recover the order without its secret key.", "CBC PADDING ORACLE  /  MODERN TRAINING")
    cue(15, "Inspect the IV and ciphertext rows. Byte fifteen is the rightmost byte. Edit the previous block to test a guess.", "BYTE INDEX 15 = RIGHTMOST BYTE  /  FIRST TARGET PADDING: 01")
    def aes_step(fraction, text, callout):
        add(cues[15]["at"] + (cues[16]["at"] - cues[15]["at"]) * fraction, text, callout)
    aes_step(.15, "CBC decrypts a block, then XORs it with the previous block. For block one, the previous block is the IV.", "PLAINTEXT = AES-DECRYPT(TARGET) XOR PREVIOUS")
    aes_step(.30, "A one-byte padding ending is 01. Two padding bytes must both be 02. Each padding byte states the length.", "01  /  02 02  /  03 03 03  /  ...  /  SIXTEEN 10 BYTES (HEX)")
    aes_step(.45, "Forge the previous byte by XORing its original value, your plaintext guess, and the desired padding.", "FORGED = ORIGINAL PREVIOUS XOR GUESS XOR PADDING")
    aes_step(.60, "An invalid response rejects our guess. A valid response is a clue, but longer padding can fool us.", "THE ENDPOINT RETURNS ONE BIT: PADDING VALID OR INVALID")
    aes_step(.75, "Flip the byte before the padding. Genuine padding 01 survives; an accidental longer ending fails.", "CONFIRM THE RESPONSE  /  REJECT FALSE POSITIVES")
    cue(16, "Keep the confirmed byte. Change the known suffix to 02 02, then recover the next byte to its left.", "RECOVER RIGHT TO LEFT  /  RESET THE SUFFIX FOR EACH PADDING LENGTH")
    add((cues[16]["at"] + cues[17]["at"]) / 2, "The flaw is the endpoint leaking padding errors. Authenticating ciphertext before decryption blocks this attack.", "AES IS NOT BROKEN  /  THIS ENDPOINT OMITS AUTHENTICATION")
    cue(17, "Export the attack template. Add the missing padding XOR term and choose all ciphertext block numbers.", "forge(): original ^ guess ^ padding  /  BLOCKS: 1 THROUGH N")
    cue(18, "Python repeats your experiment across the message. Probe results come from the game, not a saved answer.", "30 SECONDS + 5 POWER  /  EVERY 512 PROBES COST 1 MISSION SECOND")
    cue(19, "Import the recovered Python reading. Copy it to paper and check the complete order before dispatch.", "COPY TRIAL READING TO PAPER  >  CHECK MY READING")
    cue(20, "Once verified, use the checked reading in your dispatch. Checking a draft does not send a report.", "USE CHECKED READING IN DISPATCH")
    cue(21, "Our practice order says: attack Alder Bridge at six hundred. Choose the matching time, action, and destination.", "EXAMPLE ONLY: 0600  /  ATTACK  /  ALDER BRIDGE")
    cue(22, "Check all three fields before you stamp. A false report has the same consequence as running out of time.", "CHECK TIME + ACTION + DESTINATION  >  STAMP")
    cue(23, "Well done, operator. Read the result, then follow the new listening lead for the next session.", "YOUR NEXT SESSION CHANGES ITS CIRCUIT, ORDER AND KEY")

    VOICE.mkdir(parents=True, exist_ok=True)
    voice = load_voice()
    total = 0
    for index, line in enumerate(lines):
        digest = hashlib.sha256((line["spoken"] + PROFILE + VOICE_EFFECTS).encode()).hexdigest()[:12]
        name = f"ward-{index:02d}-{digest}"
        path = VOICE / (name + ".wav")
        if not path.exists():
            raw = ROOT / "Logs" / (name + "-raw.wav")
            samples, rate = voice.create(line["spoken"], voice="am_michael", speed=.9, lang="en-us", sentence_pause=.32, clause_pause=.12)
            # Keep the final consonant clear of the pitch shifter's tail window.
            sf.write(raw,np.pad(samples,(0,int(rate*.15))),rate,subtype="PCM_16")
            with wave.open(str(raw), "rb") as audio:
                duration = audio.getnframes() / audio.getframerate()
            words_per_minute = len(line["spoken"].split()) / duration * 60
            # A 20% pitch-preserving pace increase keeps the approved delivery.
            tempo = min(MAX_TEMPO, TARGET_WORDS_PER_MINUTE / words_per_minute)
            subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", str(raw),
                            "-af", VOICE_EFFECTS+f",atempo={tempo:.6f}", "-ar", "24000", "-c:a", "pcm_s16le", str(path)], check=True)
        with wave.open(str(path), "rb") as audio:
            line["seconds"] = round(audio.getnframes() / audio.getframerate(), 3)
            assert audio.getnchannels() == 1 and audio.getnframes() > 1000
        line["voice"] = "Training/Voice/" + name
        total += line["seconds"]
        print(f"VOICE {index + 1}/{len(lines)}: {line['seconds']:.1f}s — {line['text']}", flush=True)
    lines.sort(key=lambda line: line["at"])
    # Recorder calls can differ by a millisecond: a chapter must start its own
    # dialogue rather than briefly selecting the preceding explanation.
    for chapter in source["chapters"]:
        nearest = min(lines, key=lambda line: abs(line["at"] - chapter["at"]))
        if abs(nearest["at"] - chapter["at"]) < .02:
            chapter["at"] = nearest["at"]
    manifest = {"framesPerSecond": 60, "voiceProfile": PROFILE, "chapters": source["chapters"], "captions": lines}
    (FILM / (basename+".json")).write_text(json.dumps(manifest, indent=2) + "\n")
    retained = {Path(line["voice"]).name + ".wav" for line in lines}
    for manifest_path in FILM.glob('*.json'):
        if manifest_path.name.endswith('.source.json'): continue
        for line in json.loads(manifest_path.read_text()).get('captions',[]):
            if line.get('voice'): retained.add(Path(line['voice']).name+'.wav')
    archive = ROOT / "Logs/training-voice-original"
    for path in VOICE.glob("ward-*.wav"):
        if path.name in retained:
            continue
        archive.mkdir(exist_ok=True)
        shutil.move(str(path), archive / path.name)
        meta = Path(str(path) + ".meta")
        if meta.exists():shutil.move(str(meta), archive / meta.name)
    rejected = ROOT / "Assets/Resources/Training/Broforce"
    if rejected.exists():
        archive = ROOT / "Logs/BriefingChecks/rejected-chatter"
        if archive.exists():archive=archive.with_name("rejected-chatter-backup")
        shutil.move(str(rejected),archive)
        meta=Path(str(rejected)+".meta")
        if meta.exists():shutil.move(str(meta),Path(str(archive)+".meta"))
    shutil.copy2(VOICE / (Path(lines[0]["voice"]).name+".wav"), ROOT / ("Logs/BriefingChecks/"+basename+"-commander-spoken-preview.wav"))
    print(f"BRIEFING READY: {len(lines)} complete spoken lines, {total:.1f}s of local speech, 60 FPS footage.")


if __name__ == "__main__":
    main()
