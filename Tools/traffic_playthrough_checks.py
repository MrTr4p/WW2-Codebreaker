"""Actual CRT interactions for continuous capture and immutable snapshots."""
import time


def run(workspace,state,until,press,touch,desktop_touch,book_touch,type_text,capture,click,command,look):
    click(800,780);look(0)
    touch('Plug',0);touch('Outlet',0);touch('PowerSwitch',0)
    time.sleep(2.8)
    desktop_touch('Packets',0)
    until(lambda: state()['receiverApp']=='Packets')
    for address in ('10.44.0.1','10.44.0.40','10.44.0.10'):
        desktop_touch('ListenHost:'+address,0)
    desktop_touch('CaptureToggle',0)
    until(lambda: state()['envelopes']>=3,timeout=55)
    assert state()['listening'] and state()['powerUsed']==8
    desktop_touch('CaptureRow:0',0)
    until(lambda: state()['receiverPacketSelection']==0)
    capture('traffic-01-live-packet-browser')
    desktop_touch('CaptureSnapshot',0)
    until(lambda: state()['receiverSnapshotCount']>=3)
    frozen=state()['receiverSnapshotCount']
    path=next((workspace/'captures').glob('snapshot-*.txt'))
    saved=path.read_text()
    assert '10.44.0.10' in saved and 'Payload unavailable' in saved
    until(lambda: state()['envelopes']>frozen,timeout=45)
    assert state()['receiverPacketCount']==frozen and state()['listening']
    assert path.read_text()==saved
    capture('traffic-02-frozen-snapshot-recording-continues')
    desktop_touch('CaptureLive',0)
    until(lambda: state()['receiverSnapshotCount']==-1 and state()['receiverPacketCount']>frozen)
    desktop_touch('CaptureLatest',0)
    capture('traffic-03-return-to-live')
    desktop_touch('CaptureToggle',0)
    until(lambda: not state()['listening'])
    count=state()['envelopes'];elapsed=state()['elapsed']
    time.sleep(6)
    assert state()['envelopes']==count and state()['elapsed']>elapsed+4
    desktop_touch('CaptureToggle',0)
    until(lambda: state()['envelopes']>count,timeout=45)
    desktop_touch('CaptureToggle',0)
    desktop_touch('Close',0);desktop_touch('Bash',0)
    command('sniff list')
    assert 'SOURCE' in state()['receiverOutput']
    command('sniff snapshot')
    assert len(list((workspace/'captures').glob('snapshot-*.txt')))==2
    assert path.read_text()==saved
    # Install the second computer and capture inner traffic to inspect the analysis desk.
    press('Escape');time.sleep(.8);look(-43);touch('Handle',1);look(0);touch('Bay',1)
    touch('Plug',1);touch('Outlet',1);touch('PowerSwitch',1)
    time.sleep(2.8)
    command('net connect 10.44.0.10')
    command('tunnel trust 10.44.0.10');command('tunnel trust 10.44.0.20')
    command('mitm 10.44.0.10 10.44.0.20')
    until(lambda: state()['captured']>0,timeout=45)
    desktop_touch('Close',1);desktop_touch('Packets',1)
    until(lambda: state()['transmitterPacketCount']>0)
    desktop_touch('CaptureRow:0',1)
    desktop_touch('CaptureSnapshot',1)
    assert state()['proxyListening'] and state()['transmitterSnapshotCount']>0
    capture('traffic-04-inner-cipher-packet-details')
    press('F2')
    until(lambda: state()['analysisDesk'] and state()['bookReady'])
    actions={t['action'] for t in state()['bookTargets']}
    assert 'PaperAttach' not in actions and 'PaperCheck' in actions
    time.sleep(.8)  # Allow the rendered paper view to catch up with telemetry.
    capture('traffic-05-analysis-desk-without-attachment')
    print('LIVE TRAFFIC INPUT CHECKS PASSED: selectable hosts, live packet rows, packet details, saved snapshots, continued recording during snapshot inspection, stop/resume, Bash list/snapshot, proxy cipher capture and removed analysis attachment.')
