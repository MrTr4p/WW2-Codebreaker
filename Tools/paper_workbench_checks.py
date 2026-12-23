"""Physical workbench checks, driven by modeled_playthrough.py's private X display."""
import itertools
import json
import time


def run(workspace,cipher,expected,state,until,press,touch,book_touch,type_text,capture,click):
    # Derive a chosen test from captured text. No answer fields are exposed by telemetry.
    def encode(key):
        if cipher=="transposition":
            source="".join(c for c in expected if c.isalnum())
            return "".join(source[col::len(key)] for col in key)
        shifts=[key] if cipher=="caesar" else [ord(c)-65 for c in key]
        out=[]; index=0
        for char in expected:
            if "A"<=char<="Z":
                out.append(chr(65+(ord(char)-65+shifts[index%len(shifts)])%26)); index+=1
            else: out.append(char)
        return "".join(out)

    keys=range(26) if cipher=="caesar" else ("OAK","MAP","INK","LIME") if cipher=="vigenere" else list(itertools.permutations(range(3)))+list(itertools.permutations(range(4)))
    candidates={encode(k): k for k in keys}

    def order_capture():
        for path in sorted((workspace/"captures").glob("intercept_*.txt")):
            if path.read_text().strip() in candidates: return path

    until(lambda: order_capture() is not None,timeout=48)
    target_capture=order_capture();ciphertext=target_capture.read_text().strip()
    chosen=candidates[ciphertext]
    press("Escape");time.sleep(.8);touch("Analysis")
    until(lambda: state().get("bookReady",False),timeout=15)
    for index in (2,3,4): book_touch("Tab",index)
    files=sorted(p for p in (workspace/"captures").glob("intercept_*.txt") if ".meta." not in p.name)
    for _ in range(files.index(target_capture)): book_touch("Next")
    note_path=workspace/"notes/cipher-notebook.json"
    packet_id=int(target_capture.stem.split("_")[1])

    def worksheet():
        return next((s for s in json.loads(note_path.read_text())["worksheets"] if s["packetId"]==packet_id),None)

    def draft():
        sheet=worksheet();return sheet["attempts"][sheet["active"]] if sheet else {}

    book_touch("PaperAttach")
    assert state()["focus"]=="Analysis" and not (workspace/"notes/decrypted.txt").exists()
    book_touch("PaperGuess",0);type_text("ab");press("BackSpace")
    until(lambda: note_path.exists() and draft().get("guesses","").startswith("A_"))
    book_touch("PaperPattern");type_text("".join(c for c in ciphertext if c.isalpha())[:3].lower())
    book_touch("PaperNotes");type_text("compare repeated groups")
    until(lambda: draft()["notes"]=="compare repeated groups")
    capture("paper-01-patterns-pencil")
    book_touch("PaperWidthMore")
    until(lambda: draft()["width"]==5)
    book_touch("PaperColumn",1)
    until(lambda: draft()["column"]==1)
    book_touch("PaperGridNext")
    until(lambda: draft()["gridPage"]==1)
    book_touch("PaperGridPrevious");book_touch("PaperWidthLess")
    until(lambda: draft()["width"]==4 and draft()["gridPage"]==0)
    book_touch("PaperCopy");book_touch("PaperNotes");type_text(" in draft two")
    until(lambda: draft()["notes"].endswith("draft two"))
    book_touch("PaperPriorDraft")
    until(lambda: worksheet()["active"]==0)
    assert draft()["notes"]=="compare repeated groups"
    book_touch("PaperNextDraft")
    until(lambda: worksheet()["active"]==1)
    assert draft()["notes"].endswith("draft two")
    book_touch("PaperMethod",3);book_touch("PaperGuess",0);type_text("e")
    until(lambda: draft()["method"]==3 and "E" in draft()["guesses"])
    letters="".join(c for c in ciphertext if c.isalpha())
    assert draft()["guesses"]=="".join("E" if c==letters[0] else "_" for c in letters)
    method={"caesar":1,"vigenere":2,"transposition":4}[cipher]
    book_touch("PaperMethod",method)
    key_text=str(chosen) if cipher=="caesar" else chosen.lower() if cipher=="vigenere" else " ".join(str(c+1) for c in chosen)
    if cipher=="transposition" and len(chosen)==3: book_touch("PaperWidthLess")
    book_touch("PaperKey");type_text("/");book_touch("PaperApply")
    assert not (workspace/"notes/decrypted.txt").exists()
    book_touch("PaperKey");press("BackSpace")
    until(lambda: draft()["key"]=="")
    type_text(key_text)
    until(lambda: draft()["key"]==key_text)
    book_touch("PaperApply")
    until(lambda: draft()["key"]==key_text and "_" not in draft()["guesses"] and len(draft()["guesses"])>0)
    book_touch("PaperCheck")
    until(lambda: state()["verification"]=="Verified")
    capture("paper-02-solved-"+cipher)
    saved=worksheet()
    press("Escape");until(lambda: state().get("bookLift",0)==0,timeout=15)
    touch("Analysis");until(lambda: state().get("bookReady",False),timeout=15)
    assert worksheet()==saved and state()["proxyListening"] and state()["powerUsed"]==10
    book_touch("Tab",1);book_touch("Tab",4)
    assert worksheet()==saved
    until(lambda: state()["captured"]>len(files),timeout=48)
    book_touch("Next");book_touch("PaperNotes");type_text("separate intercept")
    until(lambda: "separate intercept" in note_path.read_text())
    others=[s for s in json.loads(note_path.read_text())["worksheets"] if s["packetId"]!=packet_id]
    assert any(s["attempts"][0]["notes"]=="separate intercept" and s["attempts"][0]["guesses"]=="" for s in others)
    book_touch("Previous");book_touch("PaperAttach")
    assert state()["focus"]=="Report"
    reading=(workspace/"notes/decrypted.txt").read_text().strip()
    assert "".join(c for c in reading if c.isalnum())=="".join(c for c in expected if c.isalnum())
    if "reportData" in state():
        click(500,289);until(lambda: state()["reportDropdown"]==0)
        click(500,377);until(lambda: state()["reportData"]=="0600")
        click(500,421);until(lambda: state()["reportDropdown"]==1)
        press("Home");press("Return");until(lambda: state()["reportAction"]=="Attack")
        click(500,553);until(lambda: state()["reportDropdown"]==2)
        press("Home");press("Down");press("Return");until(lambda: state()["reportDestination"]=="Alder Bridge")
    else:
        click(470,416);type_text("alder bridge")
        click(940,416);type_text("attack")
        click(400,503);type_text("0600")
        click(850,503);type_text("reinforce crossing")
    click(1209,652);time.sleep(.5)
    assert (workspace/"notes/assessment.txt").read_text().startswith("ACCEPTED\nActive\n"),state()
    assert state()["sessionNumber"]==2 and state()["friendlyCities"]==12
    assert state()["missionBriefing"] and state()["remaining"]=="08:00"
    capture("paper-03-dispatch-"+cipher)
    print("PAPER WORKBENCH INPUT CHECKS PASSED:",cipher,"pencil edits, patterns, independent drafts, substitution scope, key validation, chosen test, reopen, per-intercept notes, live reception, dispatch and next campaign session.")
