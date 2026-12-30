#!/usr/bin/env python3
"""A terrain's road graph (`roads.json`, Fdp.RoadNetwork) from its SUMO net: one centre-line segment per street between two junctions, both directions together.

    scripts/roads-from-sumo.py <terrain folder> [--box x0 y0 x1 y1]

The net's anchor is read from terrain.json. A bent street becomes a chain of straight segments through its bends. Streets wholly outside the box are left out.
"""
import argparse, json, math, os, re, sys


def simplify(P, tol):
    """Douglas-Peucker."""
    if len(P) < 3: return P
    (ax, ay), (bx, by) = P[0], P[-1]; L = math.hypot(bx - ax, by - ay) or 1e-9
    d = [abs((bx - ax) * (ay - y) - (ax - x) * (by - ay)) / L for x, y in P]
    i = max(range(len(P)), key=d.__getitem__)
    return [P[0], P[-1]] if d[i] <= tol else simplify(P[:i + 1], tol)[:-1] + simplify(P[i:], tol)


def convert(net, anchor, box):
    ax, ay = anchor
    pts = lambda s: [(float(p.split(',')[0]) - ax, float(p.split(',')[1]) - ay) for p in s.split()]
    junction = {m[1]: (float(m[3]) - ax, float(m[4]) - ay)
                for m in re.finditer(r'<junction id="([^"]+)" type="([^"]+)" x="([-\d.]+)" y="([-\d.]+)"', net) if m[2] != 'internal'}
    streets = {}
    for m in re.finditer(r'<edge id="[^":]+" from="([^"]+)" to="([^"]+)"[^>]*?>(.*?)</edge>', net, re.S):
        lanes = [l for l in re.findall(r'<lane [^>]*>', m[3]) if 'allow="pedestrian"' not in l or 'disallow="pedestrian"' in l]
        if not lanes: continue
        s = streets.setdefault(tuple(sorted((m[1], m[2]))), {'lanes': 0, 'speed': 0.0, 'from': m[1], 'to': m[2], 'shape': pts(re.search(r'shape="([^"]+)"', lanes[0])[1])})
        s['lanes'] += len(lanes); s['speed'] = max(s['speed'], *(float(re.search(r'speed="([\d.]+)"', l)[1]) for l in lanes))
    nodes, index, segments = [], {}, []

    def node(key, at):
        if key not in index:
            index[key] = len(nodes); nodes.append({'id': len(nodes), 'position': {'x': round(at[0], 2), 'y': round(at[1], 2)}})
        return index[key]

    for (a, b), s in sorted(streets.items()):
        bends = simplify(s['shape'], 2.0)[1:-1]
        P = [(s['from'], junction[s['from']])] + [(f'{a}|{b}|{i}', p) for i, p in enumerate(bends)] + [(s['to'], junction[s['to']])]
        if all(not (box[0] <= p[0] <= box[2] and box[1] <= p[1] <= box[3]) for _, p in P): continue
        for (ka, pa), (kb, pb) in zip(P, P[1:]):
            t = {'x': round(pb[0] - pa[0], 2), 'y': round(pb[1] - pa[1], 2)}
            i, j = node(ka, pa), node(kb, pb)
            segments.append({'id': len(segments), 'startNodeId': i, 'endNodeId': j,
                             'controlPoints': {'p0': nodes[i]['position'], 't0': t, 'p1': nodes[j]['position'], 't1': t},
                             'speedLimit': s['speed'], 'laneWidth': 3.2, 'laneCount': s['lanes']})
    xs, ys = [n['position']['x'] for n in nodes], [n['position']['y'] for n in nodes]
    return {'$meta': {'docType': 'Fdp.RoadNetwork', 'schemaVersion': 1}, 'linesAreCentres': True, 'nodes': nodes, 'segments': segments,
            'metadata': {'worldBounds': {'min': {'x': min(xs), 'y': min(ys)}, 'max': {'x': max(xs), 'y': max(ys)}}, 'gridCellSize': 10.0}}


if __name__ == '__main__':
    p = argparse.ArgumentParser(); p.add_argument('terrain'); p.add_argument('--box', nargs=4, type=float, default=[-1e9, -1e9, 1e9, 1e9]); a = p.parse_args()
    t = json.load(open(os.path.join(a.terrain, 'terrain.json')))['sumoNet']
    r = convert(open(os.path.join(a.terrain, t['file'])).read(), t['anchor'], a.box)
    json.dump(r, open(os.path.join(a.terrain, 'roads.json'), 'w'), indent=1)
    print(len(r['nodes']), 'nodes', len(r['segments']), 'segments', r['metadata']['worldBounds'])
