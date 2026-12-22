#!/usr/bin/env python3
"""Fails when the line coverage of an assembly is below the limit.

usage: check-coverage.py <percent> <assembly>...   (reads coverage/**/coverage.cobertura.xml)
"""
import glob
import sys
import xml.etree.ElementTree as ET

limit = float(sys.argv[1])
files = glob.glob("coverage/**/coverage.cobertura.xml", recursive=True)
if not files:
    sys.exit("error: no coverage file found")

lines = {}
for file in files:
    for package in ET.parse(file).getroot().iter("package"):
        for source in package.iter("class"):
            for line in source.find("lines"):
                key = (source.get("filename"), line.get("number"))
                covered = lines.setdefault(package.get("name"), {})
                covered[key] = covered.get(key, False) or int(line.get("hits")) > 0

failed = False
for name in sys.argv[2:]:
    found = lines.get(name)
    if not found:
        sys.exit(f"error: {name} is not in the coverage file")
    percent = 100 * sum(found.values()) / len(found)
    failed |= percent < limit
    print(f"{name}: {percent:.1f}% of {len(found)} lines")

sys.exit(f"error: coverage is below {limit}%" if failed else 0)
