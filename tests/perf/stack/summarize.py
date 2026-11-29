#!/usr/bin/env python3
"""Summarizes one run of run-perf.sh: container CPU/memory per stage, .NET runtime counters, and per-endpoint latency.
   python3 summarize.py <results folder>"""
import csv, json, os, re, statistics, sys
from collections import defaultdict

folder = sys.argv[1]

def mib(text):
    number, unit = re.match(r'([0-9.]+)\s*([KMG]i?B)', text).groups()
    return float(number) * {'KiB': 1 / 1024, 'MiB': 1, 'GiB': 1024, 'kB': 1 / 1024, 'MB': 1, 'GB': 1024}[unit]

cpu, mem = defaultdict(list), defaultdict(list)
locks, active = [], []
for line in open(os.path.join(folder, 'samples.log')):
    for name, c, m in re.findall(r'(\S+?)=([0-9.]+)%;([0-9.]+[KMG]i?B)', line):
        key = name.replace('erp101-perf-', '').replace('-1', '')
        cpu[key].append(float(c))
        mem[key].append(mib(m))
    for value in re.findall(r'lockwait=(\d+)', line):
        locks.append(int(value))
    for value in re.findall(r'active=(\d+)', line):
        active.append(int(value))
print('== containers (whole run; 100% CPU = one core)')
for key in sorted(cpu):
    print(f'  {key:10s} cpu median={statistics.median(cpu[key]):6.0f}% max={max(cpu[key]):6.0f}%   mem median={statistics.median(mem[key]):6.0f} MiB max={max(mem[key]):6.0f} MiB')
if locks:
    print(f'  postgres: active queries max={max(active)}, sessions waiting on a lock max={max(locks)} (samples={len(locks)})')

path = os.path.join(folder, 'dotnet-counters.csv')
if os.path.exists(path):
    series = defaultdict(list)
    for row in csv.DictReader(open(path, encoding='utf-8-sig')):
        name = row.get('Counter Name', '')
        try:
            series[name].append(float(row.get('Mean/Increment', '')))
        except ValueError:
            pass
    print('== .NET runtime counters')
    wanted = ('thread_pool.thread.count', 'thread_pool.queue.length', 'gc.last_collection.heap.size', 'working_set',
              'gc.pause.time', 'cpu.time', 'exceptions', 'gc.collections', 'gc.heap.total_allocated', 'contentions')
    for name in sorted(series):
        if any(w in name for w in wanted):
            values = series[name]
            print(f'  {name[:88]:88s} median={statistics.median(values):14.1f} max={max(values):14.1f}')
else:
    print('== no .NET counters file')

for run in ('load', 'stress'):
    path = os.path.join(folder, run + '.json')
    if not os.path.exists(path):
        continue
    metrics = json.load(open(path))['metrics']
    total, failed = metrics['http_reqs'], metrics['http_req_failed']
    duration = metrics['http_req_duration']
    print(f"== {run}: requests={total['count']} req/s={total['rate']:.0f} failed={100 * failed['value']:.2f}% "
          f"median={duration['med']:.0f}ms p95={duration['p(95)']:.0f}ms p99={duration['p(99)']:.0f}ms "
          f"received={metrics['data_received']['count'] / 1e9:.2f}GB")
    for key, value in sorted(metrics.items()):
        match = re.match(r'http_req_duration\{name:(.*)\}', key)
        if match and value.get('max', 0) > 0:
            print(f"    {match.group(1):28s} median={value['med']:8.0f}ms  p95={value['p(95)']:8.0f}ms")
