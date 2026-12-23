"""Real-input instrument, saved dial, public clue and dispatch checks."""
import json
import math
import os


def run(workspace, expected, state, until, press, touch, desktop_touch,
        type_text, capture, click, command, key, draw, return_to_desk):
    mode = os.environ.get('CODEBREAKER_TEST_CIPHER', 'caesar')
    saved = workspace / 'notes/cipher-notebook.json'
    notes = workspace / 'notes/decrypted.txt'

    def tab(index, tool):
        click(211 + index % 5 * 292, 119 + index // 5 * 36)
        until(lambda: state()['benchTool'] == tool)

    def circle(radius, turns):
        return [(301 + radius * math.sin(i * 2 * math.pi / 104),
                 561 - radius * math.cos(i * 2 * math.pi / 104))
                for i in range(round(turns * 104) + 1)]

    return_to_desk(); touch('Cipher')
    until(lambda: state()['focus'] == 'Cipher')
    assert state()['benchTool'] == 'wheel'
    if mode == 'caesar':
        def decode(text, shift):
            return ''.join(chr(65 + (ord(c) - 65 - shift) % 26)
                           if 'A' <= c <= 'Z' else c for c in text)
        source = next(p for p in (workspace / 'captures').glob('intercept_*.txt')
                      if any(decode(p.read_text().strip(), k) == expected for k in range(26)))
        shift = next(k for k in range(26) if decode(source.read_text().strip(), k) == expected)
        draw(circle(120, 3 / 26))
        assert state()['benchWheelSteps'] == 0, 'The outer ring must stay fixed'
        draw(circle(83, 3 / 26))
        until(lambda: state()['benchWheelSteps'] == 3)
        draw(circle(83, 1))
        until(lambda: state()['benchWheelSteps'] == 29)
        assert state()['benchShift'] == 3, 'Full turns must preserve the alignment'
        for _ in range((shift - 3) % 26): click(626, 592)
        until(lambda: state()['benchReading'] == expected)
        steps = state()['benchWheelSteps']
        capture('ten-caesar-01-rotary-dial')
        for i, tool in enumerate(('wheel', 'atbash', 'alphabets', 'periods', 'columns',
                                  'rails', 'affine', 'playfair', 'xor', 'aes')):
            tab(i, tool); capture('ten-caesar-tool-' + tool)
        click(1080, 832); capture('ten-caesar-field-evidence'); click(1220, 761)
        click(1375, 832); capture('ten-caesar-operation-chooser'); click(1090, 763)
        assert state()['sessionNumber'] == 1
        tab(0, 'wheel')
        assert state()['benchWheelSteps'] == steps and state()['benchReading'] == expected
        return_to_desk(); touch('Cipher')
        until(lambda: state()['focus'] == 'Cipher')
        until(lambda: saved.exists() and any(s['packetId'] == state()['selectedPacket']
              and s['bench']['wheelSteps'] == steps for s in json.loads(saved.read_text())['worksheets']))
        click(790, 832); until(lambda: state()['focus'] == 'Analysis')
        while state()['bookMethod'] < 9:
            until(lambda: state()['bookReady'])
            previous = state()['bookMethod']
            press('Right'); until(lambda: state()['bookMethod'] > previous)
        until(lambda: state()['bookMethod'] == 9)
        until(lambda: state()['bookReady'])
        capture('ten-caesar-tenth-reference')
        return_to_desk(); until(lambda: state()['bookLift'] < .01); touch('Cipher')
        until(lambda: state()['focus'] == 'Cipher')
        click(500, 832)
        until(lambda: state()['focus'] in ('Receiver', 'Transmitter'))
        until(lambda: (workspace / 'scripts/methods.py').exists()
              and 'KEY = ' + str(shift) in (workspace / 'scripts/methods.py').read_text())
        capture('ten-caesar-python-export')
        return_to_desk(); touch('Cipher')
        until(lambda: state()['focus'] == 'Cipher')
        assert state()['benchReading'] == expected
    elif mode == 'aes':
        from oracle_inputs import paste_code, completed_script
        from modeled_playthrough import DISPLAY
        tab(9, 'aes')
        assert 'FRAGMENT' not in (workspace / 'selected-evidence.txt').read_text()
        click(340, 524)
        until(lambda: 'offline' in state()['oracleResponse'].lower())
        assert state()['oracleQueries'] == 0
        return_to_desk(); touch('Screen', 1)
        desktop_touch('Menu', 1); desktop_touch('Packets', 1); desktop_touch('CaptureToggle', 1)
        return_to_desk(); touch('Cipher')
        click(160, 524); type_text('ff'); click(340, 524)
        until(lambda: 'INVALID PADDING' in state()['oracleResponse'])
        assert state()['oraclePosition'] == 15 and not state()['benchReading']
        click(840, 452); until(lambda: state()['oracleInspector'])
        click(300, 604); until(lambda: state()['oracleRawResponse'] == 'INVALID PADDING')
        original = bytes.fromhex((workspace / 'captures/selected.txt').read_text().split(':')[1])
        click(1375, 545); key('Control_L', True); press('a'); key('Control_L', False)
        type_text(format(original[15] ^ expected.encode()[15] ^ 1, '02x'))
        click(300, 604); until(lambda: state()['oracleRawResponse'] == 'VALID PADDING')
        assert state()['oraclePosition'] == 15, 'Raw probes must not retain unconfirmed bytes'
        capture('oracle-raw-byte-editor')
        click(1250, 750); until(lambda: not state()['oracleInspector'])
        click(840, 490); until(lambda: state()['oracleHistory'])
        assert state()['oracleHistoryCount'] >= 3 and state()['oracleValidCount'] >= 1
        capture('oracle-failed-and-valid-history')
        click(1250, 750); until(lambda: not state()['oracleHistory'])
        click(160, 524); key('Control_L', True); press('a'); key('Control_L', False)
        type_text(format(expected.encode()[15], '02x')); click(340, 524)
        until(lambda: state()['oracleValid'])
        click(620, 524); until(lambda: state()['oraclePosition'] == 14)
        capture('oracle-confirmed-first-byte')
        return_to_desk(); touch('Cipher')
        until(lambda: state()['oraclePosition'] == 14)
        click(685, 452); until(lambda: state()['oraclePosition'] == 15)
        assert not state()['oracleValid'], 'Changing target blocks must clear a pending confirmation'
        click(130, 452); until(lambda: state()['oraclePosition'] == 14)
        click(500, 832); until(lambda: state()['focus'] == 'Receiver')
        desktop_touch('RunPython', 0)
        until(lambda: not state()['receiverRunning'], timeout=45)
        assert not notes.exists(), 'Unedited attack template must not solve the order'
        click(500, 350)
        paste_code(completed_script(workspace), DISPLAY, press, key)
        desktop_touch('RunPython', 0)
        until(lambda: not state()['receiverRunning'], timeout=60)
        until(lambda: notes.exists() and notes.read_text().strip() == expected)
        assert state()['oracleQueries'] > 1000
        progress = json.loads((workspace / 'notes/oracle-progress.json').read_text())
        assert len(progress['blocks']) > 1 and progress['queries'] > 1000
        capture('oracle-python-recovery')
        return_to_desk(); touch('Cipher')
        click(300, 688); until(lambda: state()['benchReading'] == expected)
        capture('oracle-complete-reading')
    elif mode == 'playfair':
        tab(7, 'playfair'); click(480, 450); type_text('OAK')
        until(lambda: state()['benchReading'].startswith('FALCON'))
        click(508, 496); capture('ten-playfair-pair-analysis')
    elif mode == 'xor':
        tab(8, 'xor'); click(280, 676)
        compact = ''.join(c for c in expected if c.isalnum())
        until(lambda: state()['benchReading'] == compact)
        capture('ten-xor-calibration-recovery')
    else:
        raise AssertionError('Unsupported UI scenario: ' + mode)

    reading = state()['benchReading']
    if mode != 'aes':
        assert not notes.exists(), 'A trial must not silently file a report'
    click(1280, 750); until(lambda: state()['focus'] == 'Analysis')
    click(465, 751); until(lambda: state()['verification'] == 'Verified')
    capture('ten-' + mode + '-verified-paper')
    click(787, 751); until(lambda: state()['focus'] == 'Report')
    assert notes.read_text().strip() == reading
    click(1000, 289); press('Home'); press('Down'); press('Return')
    click(1000, 421); press('Home'); press('Return')
    click(1000, 553); press('Home'); press('Down'); press('Return')
    until(lambda: state()['reportReady'])
    capture('ten-' + mode + '-dispatch-ready')
    click(1209, 652); until(lambda: state()['sessionNumber'] == 2)
    assert state()['friendlyCities'] == 12
    capture('ten-' + mode + '-dispatch-accepted')
    print('TEN CIPHER INPUT CHECK PASSED: ' + mode + ' instrument, paper verification and accepted dispatch.', flush=True)
