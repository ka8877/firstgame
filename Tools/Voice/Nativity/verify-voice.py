#!/usr/bin/env python3
"""Check shipped cast identity, decoded signal and independent Korean ASR for every recording."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import unicodedata

import numpy as np
from faster_whisper import WhisperModel

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
PACKS = ("production", "visitation-production")
ASR_MODEL = "Systran/faster-whisper-small"
ASR_REVISION = "536b0662742c02347bc0e980a01041f333bce120"

def sha(p):
    with p.open("rb") as stream:
        return hashlib.file_digest(stream,"sha256").hexdigest()

def letters(text):
    return "".join(ch for ch in unicodedata.normalize("NFC", text) if ch.isalnum())

def edit_distance(a,b):
    prev = list(range(len(b)+1))
    for i, left in enumerate(a, 1):
        row = [i]
        for j, right in enumerate(b, 1):
            row.append(min(row[-1]+1, prev[j]+1, prev[j-1]+(left != right)))
        prev = row
    return prev[-1]

def pitch_range(signal):
    """Autocorrelation of voiced vowels, reported for comparison of the actual recordings."""
    estimates = []
    for start in range(0,len(signal)-700,320):
        window = signal[start:start+700].astype(np.float64)
        window -= window.mean()
        if window.std() < .035:
            continue
        ac = np.correlate(window,window,"full")[699:]
        candidates = np.where((ac[43:226]>ac[42:225]) & (ac[43:226]>=ac[44:227]) & (ac[43:226]>.62*ac[0]))[0]
        if len(candidates):
            lag = 43+candidates[np.argmax(ac[43+candidates])]
            estimates.append(16000/lag)
    return [round(float(x),1) for x in np.percentile(estimates,[10,50,90])] if estimates else []

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--model-dir',type=Path,required=True,help='Pinned faster-whisper-small model directory')
    parser.add_argument('--output',type=Path,required=True)
    parser.add_argument('--threads',type=int,default=2)
    args=parser.parse_args()
    recognizer=WhisperModel(str(args.model_dir),device="cpu",compute_type="int8",cpu_threads=args.threads,num_workers=1)
    rows=[]
    for pack in PACKS:
        recorded=json.loads((HERE/(pack+'.json')).read_text())
        ref=recorded["manifest"]
        manifest_path=ROOT/ref["file"]
        assert sha(manifest_path)==ref["sha256"]
        manifest={x["key"]:x for x in json.loads(manifest_path.read_text())["lines"]}
        assert set(manifest)=={x["key"] for x in recorded["lines"]}
        for expected in recorded["lines"]:
            key=expected["key"]
            asset=ROOT/expected["file"]
            line=manifest[key]
            assert sha(asset)==expected["sha256"] and line["castVoice"]==expected["castVoice"]
            assert hashlib.sha256(line["text"].encode()).hexdigest()==line["textSha256"]==expected["textSha256"]
            decoded=subprocess.check_output(["ffmpeg","-nostdin","-v","error","-i",str(asset),
                                             "-ac","1","-ar","16000","-f","f32le","-"])
            wave=np.frombuffer(decoded,dtype='<f4').copy()
            assert np.all(np.isfinite(wave)) and abs(len(wave)/16000-expected["seconds"]) < .15
            rms_db=float(20*np.log10(np.sqrt(np.mean(wave**2))))
            peak_db=float(20*np.log10(np.max(np.abs(wave))))
            segments,_=recognizer.transcribe(wave,language="ko",beam_size=5,temperature=0,
                                              condition_on_previous_text=False,initial_prompt=None)
            transcript=" ".join(s.text.strip() for s in segments)
            source=letters(line["text"]); edits=edit_distance(source,letters(transcript))
            cer=edits/len(source)
            passed=cer<=.35 and -34<rms_db<-10 and -14<peak_db<-.1 and 0<expected["seconds"]<60
            row=dict(key=key,speaker=line["speaker"],castVoice=line["castVoice"],sha256=expected["sha256"],
                     seconds=expected["seconds"],expected=line["text"],transcript=transcript,edits=edits,
                     characters=len(source),characterErrorRate=round(cer,4),pitchHzP10P50P90=pitch_range(wave),
                     rmsDb=round(rms_db,2),peakDb=round(peak_db,2),passed=passed)
            print(json.dumps(row,ensure_ascii=False),flush=True)
            rows.append(row)
    weighted=sum(r['edits'] for r in rows)/sum(r['characters'] for r in rows)
    passed=all(r['passed'] for r in rows) and weighted<=.15
    out=dict(asr=ASR_MODEL,revision=ASR_REVISION,modelSha256=sha(args.model_dir/"model.bin"),language="ko",
             decoder="int8 CPU, beam 5, no prompt",decodedClips=len(rows),weightedCharacterErrorRate=round(weighted,4),
             passed=passed,lines=rows)
    args.output.parent.mkdir(exist_ok=True,parents=True)
    args.output.write_text(json.dumps(out,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    raise SystemExit(0 if passed else 1)

if __name__=="__main__":
    main()
