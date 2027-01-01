"""Retain the complete inputs to the paid step audit using change rows keyed to clock.tsv."""
import csv
from pathlib import Path
import sys


def changes(folder):
    state = {}
    with (folder / 'position.tsv').open() as stream, (folder / 'clock.tsv').open() as clock:
        updates = csv.DictReader(stream, delimiter='\t')
        pending = next(updates, None)
        for tick in csv.DictReader(clock, delimiter='\t'):
            while pending and pending['frame'] == tick['frame']:
                state[pending['id']] = pending
                pending = next(updates, None)
            assert len(state) == 4
            for row in state.values():
                yield {**row, 'frame': tick['frame'], 'ms': tick['ms']}
        assert pending is None


def compress(src, dest):
    kept = 'id frame revision busy auto paidRevision x z'.split()
    def original():
        with src.open() as trace:
            for row in csv.DictReader(trace, delimiter='\t'):
                yield {k: row.get(k, '-1') for k in kept + ['ms']}
    last = {}
    with (dest / 'position.tsv').open('w', newline='') as pos:
        wr = csv.DictWriter(pos, kept, delimiter='\t', lineterminator='\n', extrasaction='ignore')
        wr.writeheader()
        for row in original():
            values = [row[k] for k in kept[2:]]
            if last.get(row['id']) != values:
                last[row['id']] = values
                wr.writerow(row)
    from itertools import zip_longest
    for a, b in zip_longest(original(), changes(dest)):
        assert a == b


if __name__ == '__main__':
    compress(Path(sys.argv[1]), Path(sys.argv[2]))
