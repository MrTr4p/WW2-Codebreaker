# WW2 Codebreaker

A modeled 3D signals office viewed from a seated, first-person position. Turn left
and right across the desk, lean into a CRT, and operate the equipment itself.
The office, computers, keyboards, carry handles, power leads, sockets and props
are mesh geometry. The active room does not use an illustrated backdrop.

## Play

Open `Assets/Scenes/Main.unity` in **Unity 6.3 LTS — 6000.3.26f1** and press Play.
**Codebreaker → Open Playable Scene** opens and frames the saved 3D office. Its
models and physical interaction colliders are editable before Play.

On this computer:

```sh
cd ~/Personal/WW2-Codebreaker
unity-editor -projectPath .
```

The current version starts in AES-CBC / Padding Oracle mode. See **Build and
verify** below to build the Linux player. The earlier padding-oracle build with
the Esc pause menu is `Builds/PaddingOraclePause/Codebreaker.x86_64`.

Press **Esc** from any view to pause the game. Mission time, capture, computer timers,
room movement and training playback stop. **Esc** or **Resume game** returns to the same
view; **Return to desk** steps away and resumes. The menu also has sound and quit controls.
A clock or training film you had already paused stays paused after resuming.
The previous traffic preview is `Builds/VariedTraffic/Codebreaker.x86_64`.
The voiced commander-briefing preview is `Builds/Briefing/Codebreaker.x86_64`.
The earlier training-film preview remains at `Builds/Training/Codebreaker.x86_64`.
The session gameplay preview is `Builds/Sessions/Codebreaker.x86_64`.
Earlier builds remain in their existing `Builds/` directories. The project stays at
`/mnt/storage/omar/Personal/WW2-Codebreaker`; the home-directory path points there.
Applications, runtimes and CLI configuration have not been moved.

## Timed campaign: twelve cities and four strongholds

Each operation starts with **12 friendly cities** and **4 enemy strongholds**.
The first recording starts the clock. Each session randomizes **Attack or Defend**,
its destination or defended positions. In the all-methods campaign, deadlines are
**six minutes for easy, eight for medium, and ten for hard**. Single-method campaigns
use a randomized six-to-ten-minute deadline.
Each session chooses a different circuit among FALCON, WOLF, SUPPLY and HARBOR,
with either host issuing the order. All twelve directed routes are possible;
self-to-self routes are excluded. A circuit never repeats in consecutive sessions.
Local templates vary headings, sentence order and operational details without a
model or network service. The recipient confirms the same action, destinations
and execution time. Wording is chosen once per session: repeated broadcasts
remain consistent and can be compared while deciphering. Decrypt
the order and stamp a matching dispatch before time expires. Setup before the first
recording is untimed. A prominent **SESSION / TIME REMAINING** strip stays visible
in every view, including paper, map, cipher and computer views. It shows the
execution time, progress, paused/setup/result state, and a final-minute alert.
Both desktop taskbars and dispatch also show session information and territory
totals. `campaign` in Bash shows the current status and last result.
The wall clock and Esc pause menu explicitly pause time; reading papers, using scripts, stopping
recording, powering off and stepping away do not pause an active operation.

- **ATTACK:** decrypt the order, select its execution time, choose **Attack** and
  select the threatened city. An accepted dispatch reinforces it. If time expires
  without an accepted report, the enemy captures that city. Attack targets, including the opening attack,
  are randomly selected from your remaining friendly cities before broadcasting.
- **DEFEND:** the enemy chooses one or more of its remaining strongholds to guard.
  Decrypt its order, choose **Defend**, and select an enemy stronghold **not named
  among its defenses**. An accepted report captures that undefended stronghold.
  The enemy always leaves a possible capture, including its last stronghold.
  Missing this deadline lets the defenses deploy and forfeits that opportunity.
- Capture **all four enemy strongholds to win**. Losing all **12 friendly cities**
  ends the operation in defeat. The field map places all 16 cities on fixed geography,
  with roads, the Alder river and bridge, hills, woods and an eastern coastline. Green/red pins follow
  current ownership. Click any city or label to inspect its situation; network
  hosts carry their IP addresses beside their pins. Capturing enemy strongholds does
  not erase friendly-city losses.

Stamping a **false report has exactly the same consequence as an expired timer**:
an ordered attack captures its target; an ordered defense forfeits the capture
opportunity. Draft transcription checks and dispatch previews do not commit a
report, so mistakes can be corrected before stamping.

An accepted report, false stamped report or expired timer resolves its session
and opens a **session report**, with the actual enemy order revealed, the reason
for success or failure, and the territory totals at the end of that session.
The result distinguishes **REPORT ACCEPTED**, **FALSE REPORT** and **TIME EXPIRED**.
After **eight seconds**, the next session starts automatically with new randomized
orders and a fresh timer. The result screen holds this timer; a running computation
finishes before continuation. Each report is saved as `notes/mission-001-report.txt`
(and so on). **Review session report** on the dispatch reopens the latest result;
reviewing it during play keeps the active timer running. The execution clock advances to the resolved
order's time, so later missions also have distinct execution times.

Beginning the next mission archives `notes/decrypted.txt` and `notes/assessment.txt`
as `notes/mission-001-decrypted.txt` and `notes/mission-001-assessment.txt` (and so on).
The active dispatch and selection are cleared, the previous desktop task is
released, and a fresh command intercept becomes selected automatically. Power,
territory, scripts, chosen variables and pencil archives carry forward. Normal
sessions remove the old relay and provide a new listening lead on the desktop,
in `briefing`, and in `listening-lead.txt`. Monitor that host on R-01 and identify
its peer before connecting T-02 to the new pair. The fixed training exercise
retains its original circuit and can resume its recorder. Old intercepts remain available
as clearly labeled archives. Orders repeat only inside their own session. Evidence must match a captured order from
**the current session**; old reports cannot be replayed. Stamping an old or
incomplete report during an active session also fails that session. Held messages
are released at a round boundary;
holding traffic does not prevent a scheduled enemy action.

The **execution time** choices follow each session. On an attack, destination means
its target; on a defense, destination means the undefended enemy place you intend
to capture. Scroll or use arrow keys to browse all cities in the dropdown.

## The analyst's desk and reference folder

Click the manila **CONFIDENTIAL** folder or press **F2** to open a large paper desk.
F2 also works while seated at a computer, including during a Python run. The mission
clock and any recorder keep running. Paper uses no additional power.
The **Method guide** explains the selected method in plain language, with a separate
training example and a button to open its instrument. **Pencil notes** opens your
writing tools. Letter counts explain their scale, and the match score compares
English and random text as clues. The kit shows your chosen Caesar shift and its
matching Python `SHIFT` value; it never chooses a key for you.

- The original intercept, including digits, stays pinned above the pencil rows.
  Click a blank and type a guess. Backspace erases. **Pencil** keeps guesses independent;
  **One shift** applies the shift implied by your guess; **Repeating** applies it at
  the same place in your trial period; **Substitution** follows matching symbols.
  **Columns** includes digits for manual transposition work.
- **One shift** also puts a circular alphabet wheel directly on the analysis paper.
  Drag or scroll it, use **− / +**, or click it and press Left/Right to rotate.
  Outer letters are ciphertext; inner letters are your reading. The shift and
  pencil blanks update together, and each draft keeps its own wheel setting.
- Click a cipher symbol to highlight it. Letter counts, coincidence and repeated
  groups show observations, without identifying the cipher or finding its key.
- Write reasoning in the ruled margin or drag the mouse to draw. **Eraser** removes
  a stroke; **Undo mark** reverses a pencil or eraser action. **Blank sheet** opens
  a larger ruled scratch page for calculations, circles and handwritten guesses.
- Write the complete reading in **Full transcription**, or finish the pencil blanks.
  **Check my reading** verifies only the supplied reading. After verification, **Use checked reading in dispatch** attaches your complete
  command order. Supporting traffic cannot be attached as an order.
- **Copy draft** preserves competing hypotheses. Each intercept has its own drafts,
  typed notes, transcription and pencil marks. They are saved in
  `notes/cipher-notebook.json` and remain available when you close and reopen the desk.
- **Reference folder** opens the physical case file, with worked examples for
  all ten methods. Mark methods Possible or Ruled
  out and explain your reasoning. Its **PAPER** tab returns to the writing desk.
  Reading references does not pause reception or the mission timer.

## Ten playable cryptography methods

Normal play begins an **AES-CBC padding oracle training operation**, a fictional
modern exercise inside the WWII room. Choose **All ten methods** at the bench to
progress from easy to hard and repeat the cycle as needed. The cipher bench's
**Choose new operation** button can also start a campaign using one chosen method.
Starting an operation resets territory and equipment; old workspace files remain.
Bash accepts `new-operation confirm` for the full progression or, for example,
`new-operation confirm playfair` for a single method. A player can launch with
`--codebreaker-cipher all` or any ID below.

| Difficulty | Cipher | Analysis instrument | ID |
| --- | --- | --- | --- |
| Easy | Caesar | Rotary alphabet dial and live reading | `caesar` |
| Easy | Atbash | Mirrored alphabet | `atbash` |
| Medium | Rail Fence | Adjustable rails and a traced zigzag | `railfence` |
| Medium | Affine | Multiplier, offset and replacement alphabet | `affine` |
| Medium | Monoalphabetic substitution | Editable replacement tiles | `substitution` |
| Medium | Columnar transposition | Movable columns and trial read order | `columns` |
| Medium | Vigenère | Period grid, keyword and individual column shifts | `vigenere` |
| Hard | Playfair | Keyword square, selectable pairs and rule tracing | `playfair` |
| Hard | XOR with a reused pad | Known-text and reference-byte comparison | `xor` |
| Hard | AES-128 (modern training) | Inspect CBC blocks, forge previous bytes, confirm padding responses, and script recovery | `aes` |

**Field evidence / clues** gives a solvable starting point for every intercept:
rail bounds, affine calibration pairs, a full substitution pangram, a column
calibration, or a short keyword candidate card. It is also available through the
`evidence` command and saved with each session. Every method has a reference page
with a separate training example. Tools apply only the player's trial settings.

Playfair merges I/J, spells out each digit, and inserts X separators (Q for XX).
Keep those filler letters when copying its reading to paper; verification accepts
this prepared form. The dispatch still uses numeric execution times.
The XOR mission explicitly reuses a pad from byte zero and supplies enough known
calibration text to recover the order. A correctly used fresh one-time pad would
not be a solvable puzzle, so it is not presented as one.

Reference basis: Friedman's [Military Cryptanalysis I–II](https://www.nsa.gov/portals/75/documents/news-features/declassified-documents/friedman-documents/publications/FOLDER_247/41748699078793.pdf).

## The cipher bench: reusable instruments

The wooden kit opens ten instrument tabs and a live trial reading. Each intercept
keeps its selected tool and trial settings in `notes/cipher-notebook.json`.

- **Caesar rotary dial:** the outer ciphertext alphabet stays fixed. Drag the
  inner finger holes like an old telephone dial, scroll, use Left/Right, or press
  − / +. The message updates immediately. Both the current shift (0–25) and the
  signed net number of steps are saved, including full turns. Reversing subtracts
  steps; Reset returns the inner ring and its counter to zero.
- **Alphabet strips:** type cipher-to-plain replacements into the lower tiles.
  Blank mappings stay unknown, and duplicate replacements are flagged.
- **Repeating-key grid:** select a period, compare each column's coincidence,
  enter a keyword, or adjust a selected column's shift. Only letters advance it.
- **Column board:** choose a width, enter a trial read order, or click two headings
  to swap. Digits occupy cells, and uneven final rows are supported.
- **Playfair and XOR:** trace letter pairs in a keyed square, or load the public
  calibration into the XOR instrument and inspect the recovered pad bytes.
- **Copy trial reading to paper** makes a separate draft. Check it, then use
  **Use checked reading in dispatch** to attach a verified command order.
- **Open Python Editor** copies your selected tool and trial settings into
  `methods.py`. Review them and run the script when power is available.

Manual instruments draw no additional power. Python retains its thirty-second
computation cost. Field evidence and the reference folder remain available from
the bench, and reception continues while studying a message.

## The two computers

There are **three powered desk bays and two movable computers**. R-01 starts in
bay 1; T-02 starts on the storage trolley to your left. Both begin off and unplugged.

- **A / D, Left / Right, or the screen edges:** turn in the chair.
- **Carry handle:** lift an unplugged computer. Click an empty bay to install it,
  or a storage trolley to remove it from the desk. Right-click cancels; Esc opens the pause menu.
- **Loose black plug:** pick it up, then click the outlet of that computer's bay.
- **Metal power switch:** boot the connected computer into its desktop.
- **Connected plug or outlet:** unplug that computer. Disconnect power before
  lifting it. Other computers keep running.
- **Screen:** lean into an already powered computer. **Esc:** pause; choose **Return to desk** to lean back.

Reinstalling a computer requires reconnecting its lead and switching it on.
Clicking an unpowered screen does not turn it on. Hardware follows the computer
when you move it; bay positions do not determine which machine is the listener.

**Shared power supply**

The whole desk has **10 power units**. This is a simultaneous usage limit, not a
battery that drains over time. Every powered computer and running action adds to
the same total, including background work on the other computer.

| Equipment or action | Power |
| --- | ---: |
| Each powered computer (including boot and idle) | 1 |
| Each active listener / recorder | 7 |
| Running Bash/Python command | 5 |
| Active T-02 proxy, forwarding or holding | 1 |

The room meter and both desktop taskbars show usage; `power` in Bash displays the
breakdown per computer. An action that would exceed 10 is refused without stopping
other work. For example, two powered PCs plus a listener use **9/10**; a cracker
would need 5 more. Two crackers also exceed the supply once computer costs are added.

Use `sniff stop` on R-01 before starting T-02's recording proxy. With both computers
on, that proxy and its recorder use exactly **10/10**. After capturing an order,
use `sniff stop` on T-02 before cracking or running Bash/Python. The proxy can keep
holding or forwarding for 1 power while recording is stopped. `mitm stop` also
releases that unit. Network controls, `help`, `power`, opening apps, and manual
paper/analysis-kit work have no additional action cost.

Stopping, disconnecting, retuning or cutting power releases the affected loads.
Crackers and shell commands release their 5 units when they finish. A completed
cracker dedicates its PC and retains its results until a power cycle or the next mission; that
computer continues drawing 1. Pausing or stepping away does not free power.
A new operation starts with both computers off and **0/10** used.

**The workstation desktop**

Each CRT has four applications: **Python Editor**, **Bash Terminal**, **Packet Capture**,
and **Training Film**. The former
Caesar and Vigenère key-test apps have been removed. Choose **Return to desk** in the Esc menu while a run
continues, and F2 takes you directly to the paper desk.

**Watch your first operation**

Open **Training Film** from either desktop, the Start menu, or the prominent
**New operator?** button. The AES-CBC film includes complete voiced instructions, chapter navigation and timer protection.

Captain Ward leads an arcade-style briefing over
new 60 FPS gameplay footage: connecting
power, using R-01, installing T-02, authorizing the simulated endpoints, capturing
the inner cipher, inspecting IV and ciphertext bytes, rejecting a failed guess, confirming a recovered byte, completing and running the Python attack, checking
the reading on paper, and stamping an accepted dispatch. Its example order is a
separate practice recording; live operations randomize their own orders and keys.

Use **Play / Pause**, **Replay**, **Previous / Next**, the chapter list, or the
seek bar. Large dialogue appears word by word beside an original talking officer
portrait. Every instruction is spoken as a complete English sentence in a deep,
gritty commander voice, at a conversational pace of roughly 170 words per minute.
The voice uses stock Kokoro speech with formant-preserving pitch adjustment,
compression and light saturation. Text appears at 3 words per second.
Exact commands appear separately beneath the dialogue. Playback defaults to **Slow**
(0.75x footage); **Normal** uses 1x. The demonstration holds at each instruction
boundary until the spoken instruction and reading time have finished.

**Space** pauses or resumes footage, commander audio and word reveal together.
**Enter** reveals the current line; once it is visible, Enter advances to the next
line. **M** toggles the voice while retaining dialogue. **Left / Right** seek
five seconds and **Home** replays from the beginning. **Choose chapter** opens
the selected film’s chapter index.
**Expand** (or **F**) enlarges the footage; **Return to computer** restores the CRT player. **Esc** pauses the film and opens the game menu.
All audio and footage are bundled locally, so the briefing works offline.

Watching holds the live mission clock, recording simulation and Python computation
timer, without changing equipment, reports, captures or power use. Closing the
film, choosing **Return to desk** in the Esc menu, or opening the paper desk with **F2** restores the
previous pause state. An operation you had already paused stays paused. Reopening
the film retains its position; press Play to continue.

Footage and dialogue/chapter timing are bundled in `Assets/StreamingAssets/Training/`.
The portrait and generated speech are in `Assets/Resources/Training/`;
`ASSET-NOTES.txt` records the image prompt and voice profile. The Broforce reference
guides the rough commander tone; the shipped audio consists of original,
complete tutorial sentences.
After building the player,
`python3 Tools/training_film.py`
records a new AES tutorial
with real input on a private Xvfb display using Vulkan GPU rendering and 60 FPS
capture. `Tools/training_dialogue.py` creates the dialogue manifest and spoken
narration using the development-only Kokoro environment documented in that file.
Its model cache stays under `~/.local/share/codebreaker-training-tools/kokoro`;
the game itself only needs the generated WAV files.
Rebuild to include the recording and sound assets, then
run `python3 Tools/training_film.py --check` to exercise the CRT player and timer
behavior. The recording tools never send input to your desktop.

The Python Editor contains editable AES, Caesar, Vigenère and frequency-count scripts.
Set `SHIFT = None` to the shift you analyzed, or `KEYWORD = ''` to your keyword.
`INPUT` chooses the capture file and `OUTPUT` chooses the reading file. The initial
values use `captures/selected.txt` and `notes/decrypted.txt`. Separate script drafts
keep your edits when switching between Caesar and Vigenère. You can rewrite the
code yourself; these are real Python programs running in the isolated workspace.

Every Python run takes **30 seconds of computer time** before executing, including
wrong-key attempts. It holds **5 power units** for that whole period. The editor
shows the remaining time, and you can keep analyzing on paper while it works.
**Cancel run** stops the attempt and releases its power; elapsed mission time is
spent. Cutting power also cancels the run. Runs issued from Bash have the same
30-second cost. The wall clock's explicit pause holds the computation timer too.

Click a line to position the cursor. Arrow keys, Home/End, Ctrl+Home/End,
Backspace/Delete, Ctrl+A/Ctrl+V, Enter and Tab support editing. Ctrl+Enter saves and
runs. The editor shows recent output; Bash retains the full output. A wrong key
produces a wrong reading and is never corrected automatically. **Attach reading
to dispatch** opens the report when the script has saved a verified command order.
Stop recording with `sniff stop` before running code if there is insufficient power.

**The map and network addresses**

Click the wall map to see each endpoint's location, callsign and IP. The physical
pin-board also carries address labels, including FALCON's command post. `net scan`
and `cat network-map.txt` show the same address book on either terminal.

| IP address | Node | Map location |
| --- | --- | --- |
| `10.44.0.1` | MAIN PORT — central hub | Westhaven HQ |
| `10.44.0.10` | FALCON | Falcon Command Post |
| `10.44.0.20` | WOLF | East Ridge |
| `10.44.0.30` | SUPPLY | North Depot |
| `10.44.0.40` | HARBOR | Ironport |
| `10.44.0.254` | CODEBREAKER — your interception station | Signals desk |

The four remote hosts and the main port can each talk to every other host. Traffic
chooses changing pairs and both directions; for example, `.10` can talk to `.30`
without involving `.1`. The hub does not send to every host on every exchange.
Routine weather, stores, transport, patrol and signal messages appear between the
mission orders. New conversations arrive every three to nine seconds; the fixed
session order and its matching confirmation repeat at randomized ten-to-forty-second
intervals. Repeated orders retain their original action, destinations and execution
time. Stopping a recorder or inspecting a capture does not stop the hosts or reset
the session clock. Setup remains untimed until the first recorder starts.

Use IPs as command arguments. On R-01, `net connect 10.44.0.10` listens to that host's
traffic with **all its peers**, including incoming traffic. Any of the five host IPs
can be selected. On T-02, `net connect 10.44.0.10 10.44.0.30` selects that exact pair
for trusted interception; authorize those two endpoints, then insert the matching
`mitm` pair. The one-IP T-02 shortcuts still choose FALCON–WOLF for `.10` or `.20`,
SUPPLY–WOLF for `.30`, and MAIN PORT–HARBOR for `.1` or `.40`. Unknown IPs, the local
proxy address and a pair containing the same host twice are rejected.
These addresses exist only in the simulation.

**Packet Capture** on either desktop shows a live packet table with packet number,
recorded time, source IP, destination IP and layer. Choose a row to inspect it.
R-01 has buttons for selecting the listening host. **Start recording** and **Stop
recording** control that computer's recorder. Recording obeys the shared power budget.
The live view follows incoming packets; select a row or page backward to inspect
older traffic, and choose **Latest** to follow new arrivals again.

**Save snapshot** writes `captures/snapshot-001.txt` (and so on) and freezes the
visible capture at that instant. New packets can keep arriving in the background;
**Return to live** shows them. Passive snapshots retain metadata only; trusted
T-02 snapshots also retain the captured inner cipher. In Bash, `sniff list` shows
recent recorded packets and `sniff snapshot` saves the same kind of snapshot without
stopping reception. Packet files and saved snapshots remain available after stopping
and resuming a recorder. Missed traffic is not recovered retroactively.

**R-01 — receiver:**

Read `briefing` for the current lead. Replace `<lead-ip>` below with that host's IP.
`net scan` lists addresses; `sniff` records who communicates with whom. Inspect
source and destination in Packet Capture to choose the pair for T-02.

```text
briefing
net scan
net connect <lead-ip>
tunnel inspect
sniff
```

`sniff` starts passive recording in both directions and begins the session
operation. R-01 records **encrypted tunnel metadata only**, under
`captures/tunnel_*.meta.txt`: endpoints, channel and transmission time. Its passive
capture exposes neither the inner cipher nor the order, even while a trusted
proxy is running. Either computer can read the proxy's shared capture files.
Press **Esc**, then choose **Return to desk** to step back. Reception continues while reading papers or using
computer controls that fit the remaining power budget. The tape reels turn while recording; the teleprinter prints inner
messages captured by T-02.

**T-02 — interference:**

First enter `sniff stop` on R-01 to free its 7 power, then use T-02:

```text
net connect <source-ip> <destination-ip>
tunnel inspect
tunnel trust <source-ip>
tunnel trust <destination-ip>
mitm <source-ip> <destination-ip>
mitm hold
mitm forward
```

An attempt to insert the proxy before both trust commands is rejected. Enter each
game command separately. This fictional exercise grants T-02 maintenance access at both
simulated endpoints. The trust commands model adding CODEBREAKER to each endpoint's
allowed identities; joining a network alone grants no trust. These are game
commands, not real SSH, VPN or TLS administration commands.

The proxy terminates two authenticated tunnel legs. It captures **future inner
cipher messages**, which require pencil analysis, the analysis kit or Python to decode.
Previously recorded envelopes never become readable. Trust is scoped to each
circuit: on logistics, authorize `10.44.0.30` and `10.44.0.20` separately before
`mitm 10.44.0.30 10.44.0.20`. Endpoint configuration persists through equipment power loss,
but a new operation resets it.

Before filing the final dispatch, restore the direct route and remove trust:

```text
mitm stop
tunnel revoke <source-ip>
tunnel revoke <destination-ip>
```

The relay can hold enemy delivery and release queued messages exactly once.
Stopping the proxy, revoking either endpoint's trust, retuning, disconnecting or
powering down T-02 restores direct delivery and releases the queue. R-01 can record encrypted metadata after T-02 recording is stopped and power is available. Turning off R-01 leaves T-02 running.
Stopping the proxy keeps endpoint trust until explicitly revoked.

The computer terminals have separate input, history, scrollback and running Bash
processes. They share mission files under `captures/`, `scripts/` and `notes/`.
Leaving a terminal preserves its session. Cutting its power terminates that
computer's running shell and clears its terminal display. Network capture runs in
the simulation, independently of either Bash process.

```text
power                       shared usage, per-PC loads and action costs
net / net status             this computer's connection and recording state
net scan                     discover the hub, four remote hosts and proxy
briefing                   current listening lead
net connect <ip>           R-01: listen to the lead host
net connect <ip> <peer-ip>  T-02: select the observed pair
net tune <ip> <peer-ip>     T-02: retune an existing connection
net disconnect               disconnect only this computer
tunnel inspect               inspect authentication, trust and route
tunnel trust <ip>          authorize CODEBREAKER at each observed endpoint
tunnel revoke <ip>         revoke trust and remove the proxy
sniff / sniff stop           start / stop this computer's recording
mitm stop                    remove the proxy and release queued messages
mitm <ip> <peer-ip>        insert T-02 on the observed circuit
mitm hold / mitm forward     hold / release enemy delivery
help                         command reference for this computer
clear                        clear this terminal's scrollback
exit                         step back while equipment keeps running
evidence                     show the current cipher's public clues
new-operation confirm        start the all-methods campaign
new-operation confirm playfair  start a single-method campaign
```

Connecting or establishing endpoint trust alone never starts recording. R-01 needs
no relay to record metadata. T-02 needs a trusted relay to record inner messages.
Changing its channel removes its relay and releases held traffic; changing the receiver's channel stops only its subscription
until `sniff` is entered again. Stopping relay recording does not disable its hold.

## Decipher and report

1. Click the **teleprinter paper** or **tape recorder** to inspect captured traffic.
   Turn pages with Left/Right, the mouse wheel, or the paper's corner marks. Lift an
   intercept sheet to bring it to the cipher bench.
2. Open the **paper desk** with **F2** to write guesses,
   circle groups and compare hypotheses. Write the final
   reading on the dispatch sheet or attach a checked command reading. The **cipher
   analysis kit** provides all ten instruments and the session's field evidence.
3. Stop recording with `sniff stop`, then edit your variables in **Python Editor**
   and run your script. **Bash Terminal** runs the same real Python programs:

   ```bash
   ls captures
   cat captures/selected.txt
   python3 scripts/crack.py
   # Set SHIFT in Python Editor first; the script saves notes/decrypted.txt.
   ```

4. Open the **dispatch sheet** in the middle of the counter. The saved reading in
   `notes/decrypted.txt` attaches automatically. You can also type the complete decrypted
   order directly onto the dispatch. Selecting Attack alone does not attach evidence.
   The sheet explains missing or mismatched fields before you stamp. Choose **Execution time**,
   **Enemy action**, and **Destination** from the three dropdowns, then click the
   **wooden rubber stamp**. The preview explains incorrect evidence or selections so you can correct them
   before stamping. A false stamped report resolves the session as a failure. A correct attack dispatch protects its city; a correct defense dispatch captures
   your selected undefended stronghold. The next session then begins.
5. Click the **wall map** to inspect the battlefield. The final reply arrives on the
   dispatch. To play again, type `new-operation confirm` at either terminal.

**Other physical controls:** click the handbook to read the manual, the fan to
start/stop it, or the wall light switch to dim/light the desk. Clicking the wall
clock explicitly pauses/resumes mission time. **Esc pauses the game, including reception, until you resume.**

**Terminal keys:** Enter executes; Up/Down recalls this machine's commands; the
mouse wheel reviews output. **F1** opens the handbook outside a terminal.
App controls stay inside the physical CRTs. Empty bays illuminate
while carrying a computer; the matching power socket pulses when holding its lead.
Small corner marks show the equipment under the pointer. Clicking a keyboard also
leans into its computer.

Keycaps depress as you type, each computer has a moving signal meter, and the CRTs
warm up and cast green or amber light. The fan head oscillates and its blades coast
to a stop, tape reels turn during recording, and the printer feeds paper gradually.
Physical actions have separate mechanical sounds. The window has animated rain
and modeled blinds; wood grain, plaster and paint wear are procedural materials.
Paper documents open as readable close-ups.

## Real Bash and Python

The prototype targets Linux and requires `/usr/bin/bwrap`, `/bin/bash`,
`/usr/bin/python3` and GNU `timeout`; these dependencies are not bundled.
Each command runs in an isolated filesystem/network/PID namespace with read-only
system runtimes and the mission workspace mounted at `/workspace`. The host home
and storage directories are absent. Commands have CPU, memory, file and output
limits and a six-second wall-clock deadline. If isolation cannot start, the game
reports the error without falling back to unrestricted execution. The manual analysis kit
works independently of Python.

Each command starts a fresh Bash process, so combine directory changes with `&&`.
The machines' sessions preserve command history and output, not shell environment
variables between commands. This is a Bash command interface, not a PTY: interactive
editors and indefinite shell jobs are not supported. `sniff` is the game's persistent
receiver subscription and is not subject to the shell timeout.

Mission files are stored in `Workspace/shift-<timestamp>/` beside Assets, or in
`Workspace/` beside the chosen built player (currently `Builds/TenCiphers/Workspace/`):

```text
briefing.txt
listening-lead.txt
network-map.txt
field-evidence.txt
selected-evidence.txt
captures/selected.txt
captures/selected-known.txt
captures/selected-reference.txt
captures/intercept_001.txt
captures/intercept_001.meta.txt
captures/tunnel_001.meta.txt
scripts/crack.py
scripts/vigenere.py
scripts/frequency.py
scripts/methods.py
scripts/cipher_tools.py
notes/cipher-notebook.json
notes/decrypted.txt
notes/assessment.txt
```

Workspaces are preserved and excluded from Git. There is no save/resume yet.
Both bots follow one randomized session plan, including its action, execution
time, attack target or defense assignments. Input-test and smoke exercises keep
a repeatable eight-minute, alternating schedule for reproducible checks. Held
delivery is modeled; session deadlines
continue independently of packet delivery.
The programmable wartime computers and secure tunnels are deliberately fictional.
Tunnel authentication and visibility are simulation rules, not a cryptographic
implementation. No real network traffic or host certificate stores are accessed.

AES missions use real AES-128-CBC with PKCS#7 padding. Each session has a fresh
cryptographically random key held in the game process; every message has a fresh
public IV. The `CBC1:iv:ciphertext` intercept exposes no key or authentication tag.
The game-owned vulnerable endpoint answers only **valid padding / invalid padding**.
There are no network addresses, sockets or external services in the oracle bridge:
Python exchanges requests with the game over redirected stdin/stdout inside its
network-isolated sandbox. The weakness is the deliberately unauthenticated endpoint
revealing padding validity. AES itself is not broken. The separate authenticated
`AES1` comparison implementation rejects tampering before decryption.

At **AES / padding oracle**, choose a ciphertext block and work from byte 15 to 0.
The IV is the preceding block for the first ciphertext block. **Inspect blocks / edit**
shows indexed 16-byte rows and an editable previous block. Send raw experiments,
restore the original, or load the current guessed probe. Raw probes never retain
bytes automatically. **Send padding probe** tests a plaintext-byte guess using
`originalPrevious XOR guess XOR padding`; known suffix bytes use the same rule.
**Confirm & keep byte** flips the byte before the forced suffix: genuine padding
survives, while accidental longer padding fails. Full-block padding is rechecked.
Changing the experiment invalidates its confirmation. Confirmed bytes persist in
the notebook; **Probe history** shows the last 256 actual manual, script and
confirmation experiments, totals, invalid attempts, and charged mission seconds.

Stop T-02 recording while keeping its trusted proxy installed and powered on the
captured circuit. Paused, disconnected, untrusted and archived endpoints reject
probes. Each intercept permits 262144 probes; every 512 probes costs one mission
second in addition to normal elapsed time. Each Python run also costs thirty
seconds and five power, including failed runs. Failure does not refund spent time.

**Open Python Editor** exports an incomplete attack to `scripts/methods.py`.
The **CBC attack** template also exists as `scripts/aes.py`. Complete the missing
padding XOR term and select ciphertext block numbers. The editable
`scripts/padding_oracle.py` contains the batch experiments, candidate confirmation,
strict unpadding, and block assembly. No key or supplied mission answer is written
to the workspace. `notes/oracle-progress.json` records only bytes recovered through
experiments, with the intercept/session and query count. A partial or unsuccessful
attack cannot write a new complete reading. Import the recovered reading at the
bench, copy it to paper, check it, and attach it to the normal dispatch. Select the
order's execution time, enemy action, and destination, then stamp the dispatch.

## Build and verify

**Codebreaker → Build Linux Prototype** prepares the saved room, validates gameplay
and the isolated interpreter, then builds the player. **Codebreaker → Run Gameplay
Checks** runs validation without a build.

```sh
unity-editor -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod Codebreaker.Editor.CodebreakerBuild.BuildLinux \
  --codebreaker-output Builds/TenMethods \
  -logFile "$PWD/Logs/codebreaker-network-build.log"
export CODEBREAKER_TEST_PLAYER="$PWD/Builds/TenMethods/Codebreaker.x86_64"
CODEBREAKER_TEST_TEN_CIPHERS_ONLY=1 python3 Tools/modeled_playthrough.py
CODEBREAKER_TEST_TEN_CIPHERS_ONLY=1 CODEBREAKER_TEST_CIPHER=playfair python3 Tools/modeled_playthrough.py
CODEBREAKER_TEST_TEN_CIPHERS_ONLY=1 CODEBREAKER_TEST_CIPHER=xor python3 Tools/modeled_playthrough.py
CODEBREAKER_TEST_TEN_CIPHERS_ONLY=1 CODEBREAKER_TEST_CIPHER=aes python3 Tools/modeled_playthrough.py
```

The live-traffic check uses `CODEBREAKER_TEST_TRAFFIC_ONLY=1` with
`CODEBREAKER_TEST_PLAYER="$PWD/Builds/LiveTraffic/Codebreaker.x86_64"`. It opens both
physical CRTs, chooses listening hosts, inspects packet rows, freezes a snapshot
while new packets arrive, returns to live, stops/resumes recording, exercises Bash
list/snapshot commands, and inspects the analysis desk. This older scenario targets the live-traffic interface.

The mouse/keyboard playthrough runs on a private Xvfb display, using read-only
`--codebreaker-input-test` telemetry. It exercises the actual 3D raycast targets and
keyboard: plugs, switches, installation, relocation and storage, matching outlets,
map/IP consistency, passive metadata visibility, untrusted/partially trusted
handshake rejection,
trusted interception, hold/forward, teardown and trust cleanup, continuous
reception during power loss, real Bash/Python,
draft correction, false stamped dispatch consequences, and accepted dispatches. Screenshots are written to
`Logs/modeled-<resolution>-*.png`. Optional dependencies: Xvfb, libXtst and Pillow.
`Tools/ui_playthrough.py` forwards to this test. The older room and bunker
playthroughs remain available for their inactive implementations.
The cipher input checks cover real inner-ring dragging, a fixed outer ring, full-turn
step counts, saved settings, all ten instrument tabs, field evidence, operation
selection, the tenth reference page, Python export, checked paper readings and
accepted dispatches. Playfair and XOR variants exercise their public clues and
complete the same dispatch flow.
The older bench mode checks alphabet alignment, partial substitution tiles, period
columns, invalid and rearranged column orders, per-intercept settings, a copied
paper draft, an accepted dispatch, and the Python handoff.
The analyst mode checks the missing-transcription explanation, typing a complete
attack order directly onto the dispatch, pencil strokes, erasing and undo, blank
scratch paper, copied drafts, reference tabs and continuing reception. It then
checks removed key-test icons, insufficient-power rejection, variable editing,
thirty-second wrong-key and correct-key Python runs, cancellation, and a successful
defense dispatch that captures an undefended stronghold. Screenshots record each
stage. Older notebook/workbench/desktop modes target the earlier interfaces.

Core checks cover all cipher vectors, worksheet serialization, territory victory
and defeat, timer boundaries, stale evidence, defended targets, explicit reading
verification, shared power accounting and real isolated Bash/Python execution.
Random-traffic checks cover 128 seeds, all twelve directed enemy routes, passive
discovery, varied headings, stable replies/repeats, changed session routes,
frame-size determinism, all ten ciphers and Python on non-legacy circuits.
For the randomized UI flow:

```sh
CODEBREAKER_TEST_PLAYER="$PWD/Builds/VariedTraffic/Codebreaker.x86_64" \
  python3 Tools/random_traffic_playthrough.py
```

```sh
xvfb-run -a -s '-screen 0 1600x900x24' Builds/LiveTraffic/Codebreaker.x86_64 \
  -force-glcore -screen-fullscreen 0 -screen-width 1600 -screen-height 900 \
  --codebreaker-smoke --codebreaker-cipher caesar -logFile "$PWD/Logs/codebreaker-smoke.log"
```

The rendered smoke sequence writes `Screenshots3D/` beside the chosen player and
`smoke-result.txt`.

## Implementation and modeling

- `Assets/Scripts/Core/PaddingOracle.cs`, `OracleMission.cs`, `OracleWorkbench.cs`:
  process-only endpoint state, bounded probe history, time charges and confirmed manual recovery.
- `Assets/Scripts/UI/OracleLabView.cs`: indexed CBC block inspector, byte editor and probe history.
- `Assets/Scripts/Runtime/OraclePython.cs`: offline stdin/stdout client and editable attack library.
- `Assets/Editor/CodebreakerOracleChecks.cs`: CBC vector, false positives, budgets, endpoint gating and time checks.
- `Assets/Scripts/Core/Ciphers/`: one class and file per cipher: `CaesarCipher.cs`,
  `AtbashCipher.cs`, `ColumnarCipher.cs`, `VigenereCipher.cs`,
  `SubstitutionCipher.cs`, `AffineCipher.cs`, `RailFenceCipher.cs`, `PlayfairCipher.cs`,
  `XorCipher.cs` and `AesCipher.cs`. `CipherText.cs` holds shared text and hex helpers.
- `Assets/Scripts/Core/CipherCatalogue.cs`: difficulty tiers and solvable public clues.
- `Assets/Scripts/Core/CipherBench.cs`, `Assets/Scripts/UI/CipherBenchView.cs`,
  `CipherInstrumentsView.cs`: ten interactive instruments and saved trial settings.
- `Assets/Scripts/Runtime/CipherPython.cs`: editable Python template and shared
  implementations for every method.
- `Assets/Editor/CodebreakerCipherChecks.cs`: known vectors, all-method mission
  completion, saved state and mixed campaign progression.
- `Assets/Editor/CodebreakerCipherBench.cs`: upgrades the saved drum into an analysis
  tray while preserving the rest of the room and retaining the old model inactive.
- `Assets/Scripts/Core/NetworkTraffic.cs`, `PacketCapture.cs`, and
  `Assets/Scripts/UI/PacketCaptureView.cs`: changing host conversations, continuous
  capture, immutable snapshots and a browsable live packet table.
- `Assets/Scripts/Core/DecryptionVerification.cs`: explicit reading verification
  without automatic key selection, including supporting traffic and archived evidence.
- `Assets/Scripts/UI/MissionProgressView.cs`: session reports, automatic continuation, evidence archiving,
  fresh intercept selection, app release and trusted-recorder resumption.
- `Assets/Scripts/UI/CampaignMapView.cs`: geographic map, roads, terrain, clickable
  city pins, live ownership and host addresses.
- `Assets/Scripts/Core/Campaign.cs`: session deadlines, enemy defense assignments,
  territory ownership, round results and campaign victory/defeat.
- `Assets/Scripts/UI/AnalystDeskView.cs`: large paper desk, handwritten strokes, eraser,
  undo, scratch sheets and pencil guesses.
- `Assets/Scripts/Core/PaperDrawing.cs`: persistent pencil geometry and independent draft copies.
- `Assets/Scripts/Core/ScriptRun.cs`: thirty-second computer-time accounting.
- `Assets/Scripts/UI/PythonNotebookView.cs`: editable scripts, key variables, templates
  and isolated execution on the modeled CRTs.
- `Assets/Scripts/Core/CipherAnalysis.cs`: reference catalogue, ciphertext-only
  measurements and per-intercept notebook records.
- `Assets/Scripts/Core/PaperWorksheet.cs`, `Assets/Scripts/UI/PaperWorkbenchView.cs`:
  independent pencil drafts, scoped guesses, repeat highlighting, trial grids and
  manual tests attached to the existing case file and dispatch flow.
- `Assets/Scripts/Core/PowerBudget.cs`: shared capacity, per-computer/action costs,
  atomic admission and live usage breakdown.
- `Assets/Scripts/Core/ComputerDesktop.cs`: dedicated app sessions and explicit
  legacy key-test simulation checks; the playable desktop now runs editable Python.
- `Assets/Scripts/UI/ComputerDesktopView.cs`, `Assets/Scripts/Scene/ComputerScreen.cs`:
  desktop, app controls, live CRT surfaces, and matching pointer coordinates.
- `Assets/Scripts/UI/CipherNotebookView.cs`, `Assets/Editor/CodebreakerAnalystBook.cs`:
  interactive dossier, pencil notes, persistence and physical folder model.
- `Assets/Scripts/Scene/HeldAnalystBook.cs`, `BookPrintCanvas.cs` and
  `Assets/Scripts/UI/HeldNotebookInteraction.cs`: manila case-folder geometry, fasteners,
  paper geometry, opening/closing/curl animations, live typesetting and page-space
  raycasts. The typesetter redraws when the content or font atlas changes.
- `Assets/Scripts/Core/EquipmentLayout.cs`: bay occupancy, placement, removal,
  cable continuity and independent power events.
- `Assets/Scripts/Core`: mission, independent receiver, relay routing/holding,
  ciphers and report validation. `DeskCommands` routes each computer's commands;
  `TunnelCommands` exposes simulated endpoint inspection, trust and revocation.
  `NetworkMap` supplies endpoint identities and addresses for commands, capture
  metadata, scans and the battlefield map.
- `Assets/Editor/CodebreakerNetworkMap.cs`: updates saved pin-board labels and adds
  FALCON without regenerating the office models.
- `Assets/Scripts/UI/ModeledOfficeView.cs`: seated camera, raycast interactions,
  carrying/plugging, desktop interactions and Bash keyboard input.
- `Assets/Scripts/UI/SignalsRoomView.cs`: shared terminal sessions and paper workflow.
- `Assets/Scripts/Scene/ModeledOffice.cs`, `ModeledComputer.cs`: model references.
- `Assets/Editor/CodebreakerModeling.cs` and `CodebreakerOfficeDetails.cs`: bevelled mesh generation, modeled equipment,
  materials, physical colliders, lights and saved scene/prefab setup.
- `Assets/Scripts/Scene/ModeledComputer.cs` and `OfficeAudio.cs`: CRT warmth, gauges,
  key motion, and synthesized mechanical audio.
- `Assets/Scripts/UI/OfficePresentation.cs`: placement guides, socket lamps and
  restrained interaction hints.
- `Assets/Resources/Shaders`: procedural workshop finishes, CRT glass and rain.
- `Assets/Scripts/Runtime/TerminalRuntime.cs`: isolated Bash/Python execution.

The active prefab is `Assets/Prefabs/ModeledSignalsOffice.prefab`. Mesh and material
assets live in `Assets/Art/ModeledOffice/`. Rebuilding normally preserves saved
models; add `--codebreaker-rebuild-models` to the Unity build command to regenerate
the prefab from the modeling code. The previous painting and bunker assets remain
inactive for reference. No generated room image is loaded by the active office.

The perspective camera fills the window; paper close-ups use a scaled 1600×900
reference canvas. The game runs natively in Unity. Noto fonts use the SIL Open Font
License at `Assets/Resources/Fonts/OFL.txt`. Keep Unity `.meta` files with their
assets. Caches, logs, workspaces and builds are excluded from Git.
