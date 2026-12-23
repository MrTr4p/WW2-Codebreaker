"""Real-input checks for the shared alphabet, periodic-position and column instruments."""
import itertools
import json
import os
import time


def run(workspace,expected,state,until,press,touch,desktop_touch,type_text,capture,click,command,key):
    if os.environ.get('CODEBREAKER_TEST_CIPHER')=='transposition':
        return run_columns(workspace,expected,state,until,press,touch,type_text,capture,click,key)

    def chord(name):
        key('Control_L',True);press(name);key('Control_L',False);time.sleep(.15)

    def decode(text,shift):
        return ''.join(chr(65+(ord(c)-65-shift)%26) if 'A'<=c<='Z' else c for c in text)

    source=next(p for p in (workspace/'captures').glob('intercept_*.txt')
                if any(decode(p.read_text().strip(),k)==expected for k in range(26)))
    ciphertext=source.read_text().strip()
    shift=next(k for k in range(26) if decode(ciphertext,k)==expected)
    letters=''.join(c for c in ciphertext if 'A'<=c<='Z')
    notes=workspace/'notes/decrypted.txt'
    saved=workspace/'notes/cipher-notebook.json'
    press('Escape');time.sleep(.8)
    capture('kit-00-modeled-instrument-tray')
    touch('Cipher');until(lambda: state()['focus']=='Cipher')
    assert state()['benchTool']=='alphabets'
    for _ in range(shift):click(453,663)
    until(lambda: state()['benchReading']==expected)
    assert state()['benchShift']==shift, 'The visible shift must match the manual alphabet alignment'
    assert not notes.exists() and state()['sessionNumber']==1
    capture('kit-01-aligned-alphabets')
    click(667,663)  # Clear the lower mapping.
    until(lambda: state()['benchAlphabet']=='_'*26)
    click(125,594);type_text('z')
    until(lambda: state()['benchAlphabet']=='Z'+'_'*25)
    capture('kit-02-manual-substitution-tiles')
    click(870,663)  # Restore A-Z.
    until(lambda: state()['benchAlphabet']=='ABCDEFGHIJKLMNOPQRSTUVWXYZ')
    click(504,125);until(lambda: state()['benchTool']=='periods')
    click(427,453);until(lambda: state()['benchPeriod']==4)
    click(647,494);until(lambda: state()['benchColumn']==2)
    assert state()['benchReading']==letters[2::4]
    assert state()['powerUsed']==10 and state()['proxyListening']
    capture('kit-03-period-column-comparison')
    click(798,125);until(lambda: state()['benchTool']=='columns')
    click(580,680);chord('a');type_text('1 1 2 4')
    until(lambda: state()['benchOrder']=='1 1 2 4')
    assert state()['benchReading']==''
    capture('kit-04-invalid-column-order')
    click(580,680);chord('a');type_text('3 1 4 2')
    until(lambda: state()['benchOrder']=='3 1 4 2' and len(state()['benchReading'])>0)
    click(217,494);click(647,494)
    until(lambda: state()['benchOrder']=='1 3 4 2')
    capture('kit-05-rearranged-column-strips')
    click(504,125);until(lambda: state()['benchTool']=='periods')
    assert state()['benchPeriod']==4 and state()['benchColumn']==2
    click(200,832);until(lambda: state()['focus']=='Analysis' and state()['analysisDesk'])
    assert state()['analysisGuide']
    time.sleep(1)
    capture('kit-03b-paper-method-guide')
    click(1280,752);until(lambda: state()['focus']=='Cipher')
    assert state()['benchTool']=='alphabets' and state()['benchPeriod']==4 and state()['benchColumn']==2
    click(504,125);until(lambda: state()['benchTool']=='periods')
    click(200,832);until(lambda: state()['focus']=='Analysis' and state()['analysisDesk'])
    click(1390,402)  # Open Pencil notes beside the method guide.
    click(1200,492);type_text('compare each position')
    until(lambda: saved.exists() and 'compare each position' in saved.read_text())
    sheet=next(s for s in json.loads(saved.read_text())['worksheets'] if s['packetId']==state()['selectedPacket'])
    assert sheet['bench']['period']==4 and sheet['bench']['order']=='1 3 4 2'
    press('Escape');time.sleep(.8);touch('Cipher');until(lambda: state()['focus']=='Cipher')
    assert state()['benchTool']=='periods' and state()['benchColumn']==2
    click(210,125);until(lambda: state()['benchTool']=='alphabets')
    for _ in range(shift):click(453,663)
    until(lambda: state()['benchReading']==expected)
    click(1280,750);until(lambda: state()['focus']=='Analysis')
    assert not notes.exists(), 'A copied trial was silently filed as evidence'
    capture('kit-06-trial-pinned-to-paper')
    click(787,751);until(lambda: state()['focus']=='Report')
    assert notes.read_text().strip()==expected
    click(1000,289);press('Home');press('Down');press('Return')
    click(1000,421);press('Home');press('Return')
    click(1000,553);press('Home');press('Down');press('Return')
    until(lambda: state()['reportReady'])
    click(1209,652);until(lambda: state()['sessionNumber']==2)
    assert state()['friendlyCities']==12 and state()['missionBriefing']
    capture('kit-07-dispatch-accepted')
    until(lambda: not state()['missionBriefing'] and state()['selectedPacketMission']==2)
    press('Escape');time.sleep(.8);touch('Cipher');until(lambda: state()['focus']=='Cipher')
    assert state()['benchAlphabet']=='ABCDEFGHIJKLMNOPQRSTUVWXYZ' and state()['benchPeriod']==3
    click(500,832);until(lambda: state()['focus']=='Receiver' and state()['receiverApp']=='Scripts')
    capture('kit-08-python-handoff')
    print('CIPHER BENCH INPUT CHECKS PASSED: modeled kit, aligned and arbitrary alphabets, unknown pencil map, period columns, live reception, invalid orders, physical column swapping, per-intercept persistence, paper handoff, accepted dispatch and Python handoff.',flush=True)


def run_columns(workspace,expected,state,until,press,touch,type_text,capture,click,key):
    compact=''.join(c for c in expected if c.isalnum())
    candidates={''.join(compact[col::len(order)] for col in order):order
                for width in (3,4) for order in itertools.permutations(range(width))}
    source=next(p for p in (workspace/'captures').glob('intercept_*.txt') if p.read_text().strip() in candidates)
    order=candidates[source.read_text().strip()]
    press('Escape');time.sleep(.8);touch('Cipher');until(lambda: state()['focus']=='Cipher')
    click(798,125);until(lambda: state()['benchTool']=='columns')
    if len(order)==3:click(129,453)
    until(lambda: state()['benchWidth']==len(order))
    click(580,680);key('Control_L',True);press('a');key('Control_L',False)
    type_text(' '.join(str(c+1) for c in order))
    until(lambda: state()['benchReading']==compact)
    assert state()['powerUsed']==10 and state()['proxyListening']
    capture('kit-transposition-01-reconstructed-order')
    click(1280,750);until(lambda: state()['focus']=='Analysis')
    click(787,751);until(lambda: state()['focus']=='Report')
    assert (workspace/'notes/decrypted.txt').read_text().strip()==compact
    click(1000,289);press('Home');press('Down');press('Return')
    click(1000,421);press('Home');press('Return')
    click(1000,553);press('Home');press('Down');press('Return')
    until(lambda: state()['reportReady'])
    click(1209,652);until(lambda: state()['sessionNumber']==2)
    assert state()['friendlyCities']==12 and state()['missionBriefing']
    capture('kit-transposition-02-dispatch-accepted')
    print('CIPHER BENCH TRANSPOSITION CHECK PASSED: real transposition mission, chosen width and read order, uneven rows, digits, continuous reception, paper handoff and accepted dispatch.',flush=True)
