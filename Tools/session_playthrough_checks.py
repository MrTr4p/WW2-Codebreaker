"""Real input checks for session reports, automatic continuation and false dispatches."""
import re
import time


def run(workspace, expected, state, until, press, touch, type_text, capture, click, key, command):
    names = ['Westhaven HQ', 'Alder Bridge', 'East Ridge', 'North Depot',
             'Falcon Command Post', 'Ironport', 'Oakfield', 'Rivergate', 'Stoneford',
             'Ashbury', 'Pinecrest', 'Millhaven', 'Greywick', 'Southbank', 'Elmstead', 'Kingscross']

    def decode(text, shift):
        return ''.join(chr(65 + (ord(c)-65-shift) % 26) if 'A' <= c <= 'Z' else c for c in text)

    packets = lambda: sorted(p for p in (workspace/'captures').glob('intercept_*.txt') if '.meta.' not in p.name)
    until(lambda: any(decode(p.read_text().strip(), k) == expected for p in packets() for k in range(26)))
    shift = next(k for k in range(26) if any(decode(p.read_text().strip(), k) == expected for p in packets()))

    def current_order(action):
        # This test deliberately uses the repeatable input exercise. The active
        # selected file is replaced when the next session's first order arrives.
        until(lambda: state()['selectedPacketMission'] == state()['sessionNumber'])
        plain = decode((workspace/'captures/selected.txt').read_text().strip(), shift)
        assert f'. {action.upper()} ' in plain, plain
        return plain

    def continue_automatically(number):
        # Send no input: the result must clear, archive the old files, and select
        # a fresh intercept without Enter, Escape or a Begin Session button.
        until(lambda: state()['sessionNumber'] == number and not state()['missionBriefing'])
        until(lambda: state()['selectedPacketMission'] == number)
        assert (workspace/f'notes/mission-{number-1:03d}-report.txt').exists()
        assert (workspace/f'notes/mission-{number-1:03d}-assessment.txt').exists()
        assert not (workspace/'notes/assessment.txt').exists()
        assert state()['reportTranscription'] == '' and state()['reportAction'] == ''

    def choose(x, y, index):
        click(x, y); press('Home')
        for _ in range(index): press('Down')
        press('Return')

    def report(plain, action, destination, correct_time=True):
        if state()['focus'] != 'Report':
            press('Escape'); time.sleep(.8); touch('Dispatch')
        click(350, 310)
        key('Control_L', True); press('a'); key('Control_L', False)
        type_text(plain.lower())
        choose(1000, 289, 1 if correct_time else 3)
        choose(1000, 421, 0 if action == 'Attack' else 1)
        choose(1000, 553, names.index(destination))
        normalize = lambda value: re.sub(r'[^A-Z0-9]', '', value.upper())
        until(lambda: normalize(state()['reportTranscription']) == normalize(plain) and state()['reportDestination'] == destination)

    assert state()['sessionState'] == 'SESSION ACTIVE' and state()['sessionDuration'] == 480
    initial = state()['remaining']; time.sleep(1.2)
    assert state()['remaining'] != initial, 'Visible session countdown did not advance'
    capture('session-01-active-computer-timer')
    press('Escape'); time.sleep(.8); touch('Map')
    until(lambda: len(state()['mapPins']) == 16)
    capture('session-02-map-timer')
    press('Escape'); press('F2')
    until(lambda: state()['bookReady'])
    capture('session-03-paper-timer')
    press('Escape'); time.sleep(.8)

    report(expected, 'Attack', 'Alder Bridge', correct_time=False)
    assert not state()['reportReady'], 'Wrong execution time passed draft assessment'
    # Resolve a session while Python is still using its workspace. Automatic
    # continuation must wait for the real run before archiving or resetting apps.
    press('Escape'); time.sleep(.8); touch('Screen',1)
    command('sniff stop')
    command("python3 -c 'print(1)'")
    until(lambda: state()['transmitterRunning'])
    press('Escape'); time.sleep(.8); touch('Dispatch')
    click(1209, 652)
    until(lambda: state()['sessionNumber'] == 2 and state()['missionBriefing'])
    assert state()['lastSessionReason'] == 'FalseReport' and state()['friendlyCities'] == 11
    assert (workspace/'notes/assessment.txt').read_text().startswith('FAILED\n')
    remaining = state()['remaining']; time.sleep(1.2)
    assert state()['remaining'] == remaining and state()['sessionState'] == 'SESSION RESULT'
    assert 'SESSION 1 / FAILED / FALSE REPORT' in state()['sessionReport']
    assert 'CITIES HELD 11/12' in state()['sessionReport']
    capture('session-04-false-attack-report-city-lost')
    time.sleep(8)
    assert state()['missionBriefing'] and state()['transmitterRunning']
    assert state()['remaining'] == remaining, 'Computation must not spend the next session timer'
    capture('session-04b-automatic-continuation-waits-for-python')
    continue_automatically(2)
    plain = current_order('Defend')
    press('Escape'); time.sleep(.8); touch('Map')
    until(lambda: len(state()['mapPins']) == 16)
    assert next(p for p in state()['mapPins'] if p['name'] == 'Alder Bridge')['owner'] == 'Enemy'
    capture('session-05-lost-city-red')

    defended = next(name for name in names[2:6] if name.upper() in plain)
    report(plain, 'Defend', defended)
    assert not state()['reportReady'], 'Defended destination passed draft assessment'
    click(1209, 652)
    until(lambda: state()['sessionNumber'] == 3 and state()['missionBriefing'])
    assert state()['lastSessionReason'] == 'FalseReport'
    assert state()['friendlyCities'] == 11 and state()['capturedStrongholds'] == 0
    capture('session-06-false-defense-report-opportunity-missed')

    continue_automatically(3); plain = current_order('Attack')
    target = re.search(r'ATTACK (.+?) AT \d{4}', plain).group(1)
    target = next(name for name in names if name.upper() == target)
    report(plain, 'Attack', target)
    until(lambda: state()['reportReady'])
    click(1209, 652)
    until(lambda: state()['sessionNumber'] == 4 and state()['missionBriefing'])
    assert state()['lastSessionReason'] == 'ReportAccepted' and state()['friendlyCities'] == 11
    capture('session-07-correct-attack-report-city-held')

    assert 'SUCCESS / REPORT ACCEPTED' in state()['sessionReport']
    continue_automatically(4); plain = current_order('Defend')
    target = next(name for name in names[2:6] if name.upper() not in plain)
    report(plain, 'Defend', target)
    until(lambda: state()['reportReady'])
    click(1209, 652)
    until(lambda: state()['sessionNumber'] == 5 and state()['missionBriefing'])
    assert state()['lastSessionReason'] == 'ReportAccepted' and state()['capturedStrongholds'] == 1
    capture('session-08-correct-defense-report-stronghold-captured')
    continue_automatically(5); current_order('Attack')
    # Reviewing a finished session must preserve the active session and timer.
    press('Escape'); time.sleep(.8); touch('Dispatch')
    click(280,827)
    until(lambda: state()['reviewingSessionReport'])
    remaining=state()['remaining'];time.sleep(1.2)
    assert state()['remaining'] != remaining and state()['sessionNumber'] == 5
    capture('session-09-review-saved-result-with-live-timer')
    click(780,724);until(lambda: not state()['reviewingSessionReport'])
    press('Escape'); time.sleep(.8); touch('Map')
    until(lambda: len(state()['mapPins']) == 16)
    assert next(p for p in state()['mapPins'] if p['name'] == target)['owner'] == 'Allied'
    capture('session-09-captured-stronghold-green')
    print('SESSION INPUT CHECKS PASSED: visible countdown in computer, map and paper views; '
          'false attack loses its city; false defense forfeits capture; result holds next timer; '
          'automatic continuation without input; saved reports and archived readings; live-timer review; '
          'active Python completes before automatic cleanup; '
          'correct attack holds its city; correct defense captures a stronghold; map ownership follows results.', flush=True)
