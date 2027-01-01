"""Derive paired foot and root samples plus the request clock from one full fight.
Run with a local frames.tsv path and output directory. Keep both endpoints of
each moving pair. The first sample per role defines its standing ankle plane.
"""
from pathlib import Path
import csv, hashlib, math, sys

fields = "id frame ms dt revision x z yaw footLx footLy footLz footRx footRy footRz".split()
roles = ('paladin','cleric','soldier','thief')


def reduce_frames(path, dest):
    dest.mkdir(parents=True,exist_ok=True)
    with path.open() as source, (dest/'moving.tsv').open('w',newline='') as segment, (dest/'clock.tsv').open('w',newline='') as clock:
        sw=csv.DictWriter(segment,fields,delimiter='\t',lineterminator='\n',extrasaction='ignore')
        cw=csv.DictWriter(clock,['id','frame','ms'],delimiter='\t',lineterminator='\n',extrasaction='ignore')
        sw.writeheader()
        cw.writeheader()
        prev={}
        kept={}
        for row in csv.DictReader(source,delimiter='\t'):
            actor=row['id'].split('.')[-1]
            if actor not in roles: continue
            if actor=='paladin': cw.writerow(row)
            last=prev.get(actor)
            if last is None:
                sw.writerow(row)
                kept[actor]=row
            elif math.hypot(float(row['x'])-float(last['x']),float(row['z'])-float(last['z']))>0.0002:
                if kept[actor] is not last: sw.writerow(last)
                sw.writerow(row)
                kept[actor]=row
            prev[actor]=row
    (dest/'frames.sha256').write_text(hashlib.sha256(path.read_bytes()).hexdigest()+'\n',encoding='ascii')


if __name__=='__main__':
    reduce_frames(Path(sys.argv[1]),Path(sys.argv[2]))
