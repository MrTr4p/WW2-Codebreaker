"""Real mouse/keyboard checks for manual keys, Python editing and campaign dispatches."""
import re
import time


def run(workspace, expected, state, until, press, touch, book_touch,
        desktop_touch, type_text, capture, click, command, key):
    def chord(modifier, name):
        key(modifier, True)
        press(name)
        key(modifier, False)
        time.sleep(.2)

    def decode(text, shift):
        return ''.join(chr(65 + (ord(c)-65-shift) % 26) if 'A' <= c <= 'Z' else c for c in text)

    def packets():
        return sorted(p for p in (workspace/'captures').glob('intercept_*.txt') if '.meta.' not in p.name)

    until(lambda: any(decode(p.read_text().strip(), k) == expected for p in packets() for k in range(26)), timeout=48)
    source = next(p for p in packets() if any(decode(p.read_text().strip(), k) == expected for k in range(26)))
    shift = next(k for k in range(26) if decode(source.read_text().strip(), k) == expected)
    command('sniff stop')
    desktop_touch('Close', 1)
    desktop_touch('Caesar', 1)
    desktop_touch('Crack', 1)
    assert not state()['transmitterLocked'] and 'Enter the shift' in state()['transmitterNotice']
    desktop_touch('TrialKey', 1)
    type_text('26')
    press('Return')
    desktop_touch('Crack', 1)
    assert not state()['transmitterLocked'], 'Invalid manual key started a job'
    desktop_touch('TrialKey', 1)
    chord('Control_L', 'a')
    type_text(str((shift+1) % 26))
    press('Return')
    desktop_touch('Crack', 1)
    until(lambda: state()['transmitterCrackComplete'])
    desktop_touch('CheckReading', 1)
    until(lambda: state()['verification']=='Incorrect')
    desktop_touch('SaveReading', 1)
    notes = workspace/'notes/decrypted.txt'
    assert notes.read_text().strip() != expected, 'Tool silently fixed a wrong manual shift'
    capture('campaign-01-wrong-manual-shift')
    press('Escape')
    time.sleep(.8)
    touch('PowerSwitch', 1)
    touch('PowerSwitch', 1)
    time.sleep(2.8)
    desktop_touch('Scripts', 1)
    desktop_touch('RunPython', 1)
    until(lambda: 'ValueError' in state()['transmitterOutput'])
    assert notes.read_text().strip() != expected
    chord('Control_L', 'Home')
    for _ in range(3):
        press('Down')
    press('End')
    for _ in range(4):
        press('BackSpace')
    type_text(str(shift))
    chord('Control_L', 'Return')
    until(lambda: notes.read_text().strip() == expected)
    assert f'SHIFT = {shift}' in (workspace/'scripts/crack.py').read_text()
    capture('campaign-02-python-variable-edit')
    press('Escape')
    time.sleep(.8)

    def dispatch(action, target, execution):
        if state()['focus']!='Report':
            touch('Dispatch')
        click(500, 289)
        press('Home'); press('Down'); press('Return')
        until(lambda: state()['reportData'] == execution)
        click(500, 421)
        press('Home')
        if action == 'Defend':
            press('Down')
        press('Return')
        click(500, 553)
        press('Home')
        names = ['Westhaven HQ', 'Alder Bridge', 'East Ridge', 'North Depot',
                 'Falcon Command Post', 'Ironport', 'Oakfield', 'Rivergate',
                 'Stoneford', 'Ashbury', 'Pinecrest', 'Millhaven', 'Greywick',
                 'Southbank', 'Elmstead', 'Kingscross']
        for _ in range(names.index(target)):
            press('Down')
        press('Return')
        until(lambda: state()['reportDestination'] == target)
        click(1209, 652)
        time.sleep(.5)

    dispatch('Attack', 'Alder Bridge', '0600')
    until(lambda: state()['sessionNumber'] == 2)
    assert state()['friendlyCities'] == 12 and state()['capturedStrongholds'] == 0
    assert state()['missionBriefing'] and state()['remaining']=='08:00'
    time.sleep(1)
    assert state()['remaining']=='08:00', 'The next mission timer ran during its briefing'
    capture('campaign-03-attack-repelled')
    until(lambda: not state()['missionBriefing'])
    until(lambda: state()['selectedPacketMission']==2 and state()['proxyListening'])
    assert (workspace/'notes/mission-001-decrypted.txt').read_text().strip()==expected
    assert not notes.exists(), 'The previous decryption stayed active in the new mission'
    assert not state()['receiverLocked'] and not state()['transmitterLocked']
    assert (workspace/'captures/selected.txt').read_text().strip()!=source.read_text().strip()
    capture('campaign-03b-new-mission-intercept')
    press('Escape'); time.sleep(.8)
    touch('Screen', 1); time.sleep(.8)
    if state()['transmitterApp']!='Bash':
        desktop_touch('Bash', 1)

    def defense_packet():
        for path in packets():
            plain = decode(path.read_text().strip(), shift)
            if '. DEFEND ' in plain:
                return path, plain

    until(lambda: defense_packet() is not None, timeout=48)
    source, plain = defense_packet()
    command('sniff stop')
    assert (workspace/'captures/selected.txt').read_text().strip()==source.read_text().strip(), 'New mission did not select its own order'
    desktop_touch('Close', 1); desktop_touch('Scripts', 1)
    chord('Control_L', 'Return')
    until(lambda: notes.read_text().strip() == plain)
    until(lambda: state()['verification']=='Verified')
    capture('campaign-04-decrypted-defense')
    target = next(name for name in ['East Ridge', 'North Depot', 'Falcon Command Post', 'Ironport']
                  if name.upper() not in plain)
    execution = re.search(r' AT (\d{4})', plain).group(1)
    press('Escape'); time.sleep(.8)
    dispatch('Defend', target, execution)
    until(lambda: state()['sessionNumber'] == 3)
    assert state()['capturedStrongholds'] == 1 and state()['friendlyCities'] == 12
    assert state()['missionBriefing']
    capture('campaign-05-undefended-city-captured')
    until(lambda: not state()['missionBriefing'])
    until(lambda: state()['selectedPacketMission']==3)
    press('Escape'); time.sleep(.8)
    touch('Map')
    until(lambda: len(state().get('mapPins',[]))==16)
    assert next(p for p in state()['mapPins'] if p['name']==target)['owner']=='Allied'
    capture('campaign-06-sixteen-city-map')
    print('CAMPAIGN INPUT CHECKS PASSED: required manual key, invalid key rejection, wrong key retained, '
          'script variable editing, real Python, attack defense, next-session capture, decoded defense '
          'dispatch, undefended stronghold capture and sixteen-city map.', flush=True)
