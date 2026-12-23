"""Mouse/keyboard regression for manual dispatch, paper marks and timed Python."""
import json
import math
import re
import time


def run(workspace, expected, state, until, press, touch, book_touch, desktop_touch,
        type_text, capture, click, command, key, draw, scroll):
    def chord(modifier, name):
        key(modifier, True); press(name); key(modifier, False); time.sleep(.15)

    def decode(text, shift):
        return ''.join(chr(65+(ord(c)-65-shift)%26) if 'A' <= c <= 'Z' else c for c in text)

    source = next(p for p in (workspace/'captures').glob('intercept_*.txt')
                  if any(decode(p.read_text().strip(), k) == expected for k in range(26)))
    shift = next(k for k in range(26) if decode(source.read_text().strip(), k) == expected)
    notes = workspace/'notes/decrypted.txt'
    note_path = workspace/'notes/cipher-notebook.json'

    def sheet():
        return next(s for s in json.loads(note_path.read_text())['worksheets'] if s['packetId'] == state()['bookPacket'])

    def draft():
        saved = sheet()
        return saved['attempts'][saved['active']]

    def choose(action, target, execution):
        click(1000,289);press('Home');press('Down');press('Return')
        until(lambda: state()['reportData'] == execution)
        click(1000,421);press('Home')
        if action == 'Defend':press('Down')
        press('Return')
        names = ['Westhaven HQ','Alder Bridge','East Ridge','North Depot','Falcon Command Post','Ironport',
                 'Oakfield','Rivergate','Stoneford','Ashbury','Pinecrest','Millhaven','Greywick','Southbank','Elmstead','Kingscross']
        click(1000,553);press('Home')
        for _ in range(names.index(target)):press('Down')
        press('Return')
        until(lambda: state()['reportDestination'] == target)

    # The original failure: choosing Attack with no attached reading.
    press('Escape');time.sleep(.8);touch('Dispatch')
    click(1000,421);press('Home');press('Return')
    assert not state()['reportReady'] and state()['sessionNumber'] == 1
    capture('analyst-01-missing-attachment-explained')
    press('Escape');press('F2')
    until(lambda: state()['analysisDesk'] and state()['bookReady'])
    assert state()['analysisGuide'], 'The paper desk should explain the selected method by default'
    assert all(t['action'] != 'PaperAttach' for t in state()['bookTargets'])
    time.sleep(1)
    capture('analyst-01b-step-by-step-analysis-guide')
    book_touch('PaperGuess',0);type_text('ab');press('BackSpace')
    until(lambda: note_path.exists() and draft()['guesses'].startswith('A_'))
    book_touch('NotesTab');book_touch('PaperNotes');type_text('compare repeated letters')
    until(lambda: draft()['notes'] == 'compare repeated letters')
    draw([(1120,600),(1150,580),(1190,600),(1150,620),(1120,600)])
    until(lambda: state()['pencilStrokes'] == 1)
    book_touch('Eraser');draw([(1150,580),(1152,582)])
    until(lambda: state()['pencilStrokes'] == 0)
    book_touch('Undo');until(lambda: state()['pencilStrokes'] == 1)
    book_touch('Pencil')
    capture('analyst-02-pencil-notes-and-eraser')
    book_touch('BlankSheet')
    draw([(200,350),(240,320),(280,350),(240,380),(200,350)])
    until(lambda: state()['pencilStrokes'] == 1)
    capture('analyst-03-full-scratch-sheet')
    book_touch('BlankSheet');book_touch('PaperCopy')
    book_touch('Undo')
    until(lambda: len(sheet()['attempts']) == 2)
    assert len(sheet()['attempts'][0]['drawing']['strokes']) == 1
    book_touch('Reference');until(lambda: not state()['analysisDesk'])
    book_touch('Tab',1);capture('analyst-04-reference-folder');book_touch('Tab',4)
    until(lambda: state()['analysisDesk'])
    assert state()['proxyListening'] and state()['powerUsed'] == 10
    # The Caesar wheel lives on the paper and shares the player's pencil draft.
    book_touch('PaperMethod',1)
    until(lambda: draft()['method'] == 1 and draft()['key'] == '')
    ciphertext = (workspace/f"captures/intercept_{state()['bookPacket']:03d}.txt").read_text().strip()

    def wheel_matches(value):
        trial = draft()
        letters = ''.join(c for c in decode(ciphertext, value) if 'A' <= c <= 'Z')
        return trial['key'] == str(value) and trial['guesses'] == letters

    book_touch('PaperShiftLess');until(lambda: wheel_matches(25))
    book_touch('PaperShiftMore');until(lambda: wheel_matches(0))
    angle = 3*2*math.pi/26
    draw([(268,378),(268+77*math.sin(angle/2),455-77*math.cos(angle/2)),
          (268+77*math.sin(angle),455-77*math.cos(angle))])
    until(lambda: wheel_matches(3))
    press('Right');until(lambda: wheel_matches(4))
    press('Left');until(lambda: wheel_matches(3))
    scroll(268,378,1);until(lambda: wheel_matches(4))
    scroll(268,378,-1);until(lambda: wheel_matches(3))
    first = next(c for c in ciphertext if 'A' <= c <= 'Z')
    book_touch('PaperGuess',0);type_text(decode(first,5).lower())
    until(lambda: wheel_matches(5))
    capture('analyst-04b-caesar-wheel-on-paper')
    book_touch('PaperCopy');book_touch('PaperShiftMore')
    until(lambda: wheel_matches(6))
    book_touch('PaperPriorDraft');until(lambda: wheel_matches(5))
    book_touch('BlankSheet');book_touch('BlankSheet')
    assert wheel_matches(5)
    saved_packet = state()['bookPacket']
    book_touch('Next')
    assert state()['bookPacket'] != saved_packet
    book_touch('Previous');until(lambda: wheel_matches(5))
    press('Escape');press('F2');until(lambda: state()['analysisDesk'] and state()['bookReady'])
    assert wheel_matches(5) and state()['proxyListening'] and state()['powerUsed'] == 10
    print('CAESAR PAPER WHEEL CHECKS PASSED: wraparound, drag, arrows, scrolling, pencil synchronization, independent copies, intercepts and reopen.',flush=True)
    # A direct handwritten transcription can now complete the attack.
    press('Escape');time.sleep(.8);touch('Dispatch')
    until(lambda: state()['focus'] == 'Report')
    click(350,310);type_text(expected.lower())
    until(lambda: state()['reportTranscription'].strip() == expected.lower())
    choose('Attack','Alder Bridge','0600')
    until(lambda: state()['reportReady'])
    capture('analyst-05-manual-attack-ready')
    click(1209,652);until(lambda: state()['sessionNumber'] == 2)
    assert state()['friendlyCities'] == 12 and state()['missionBriefing']
    capture('analyst-06-attack-accepted')
    until(lambda: not state()['missionBriefing'] and state()['selectedPacketMission'] == 2)
    press('Escape');time.sleep(.8);touch('Screen',1);time.sleep(.8)
    if state()['transmitterApp'] != 'Desktop':desktop_touch('Close',1)
    actions = {t['action'] for t in state()['desktopTargets'] if t['index'] == 1}
    assert 'Caesar' not in actions and 'Vigenere' not in actions
    desktop_touch('Scripts',1)
    desktop_touch('RunPython',1)
    assert not state()['transmitterRunning'] and 'Not enough power' in state()['transmitterNotice']
    desktop_touch('Close',1);desktop_touch('Bash',1);command('sniff stop')
    desktop_touch('Close',1);desktop_touch('Scripts',1)

    def set_shift(old, value):
        chord('Control_L','Home')
        for _ in range(3):press('Down')
        press('End')
        for _ in old:press('BackSpace')
        type_text(str(value))

    wrong = (shift+1)%26
    set_shift('None', wrong)
    desktop_touch('VigenereTemplate',1);desktop_touch('CaesarTemplate',1)
    desktop_touch('RunPython',1)
    until(lambda: state()['transmitterRunning'])
    start = time.monotonic()
    assert state()['powerUsed'] == 8
    press('F2');until(lambda: state()['focus'] == 'Analysis')
    assert not notes.exists(), 'Python produced a result before computer time elapsed'
    capture('analyst-07-working-on-paper-during-computation')
    until(lambda: not state()['transmitterRunning'],timeout=48)
    assert time.monotonic()-start >= 27
    wrong_reading = notes.read_text().strip()
    assert '. DEFEND ' not in wrong_reading
    press('Escape');time.sleep(.8);touch('Screen',1);time.sleep(.8)
    desktop_touch('CheckSavedReading',1)
    until(lambda: state()['verification'] == 'Incorrect')
    capture('analyst-08-wrong-script-key-kept')
    set_shift(str(wrong),shift)
    desktop_touch('RunPython',1);until(lambda: state()['transmitterRunning'])
    desktop_touch('CancelPython',1)
    until(lambda: not state()['transmitterRunning'] and state()['powerUsed'] == 3)
    assert notes.read_text().strip() == wrong_reading
    desktop_touch('RunPython',1);until(lambda: state()['transmitterRunning'])
    until(lambda: not state()['transmitterRunning'],timeout=48)
    reading = notes.read_text().strip()
    assert '. DEFEND ' in reading and f'SHIFT = {shift}' in (workspace/'scripts/crack.py').read_text()
    desktop_touch('CheckSavedReading',1);until(lambda: state()['focus'] == 'Report')
    target = next(name for name in ['East Ridge','North Depot','Falcon Command Post','Ironport'] if name.upper() not in reading)
    execution = re.search(r' AT (\d{4})',reading).group(1)
    choose('Defend',target,execution)
    until(lambda: state()['reportReady'])
    capture('analyst-09-script-defense-ready')
    click(1209,652);until(lambda: state()['sessionNumber'] == 3)
    assert state()['capturedStrongholds'] == 1 and state()['friendlyCities'] == 12
    capture('analyst-10-defense-accepted')
    print('ANALYST DESK CHECKS PASSED: missing attachment, direct manual attack, pencil/erase/undo, scratch sheet, copied drafts, reference tabs, live reception, removed apps, power admission, timed wrong/correct Python, cancellation, script variables and defense capture.',flush=True)
