#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-only
"""Read a hash-pinned ONNX protobuf without ONNX Runtime or third-party Python packages."""
from collections import Counter
from pathlib import Path
import argparse
import hashlib
import json
import struct

def wire(data):
    at = 0
    def vint():
        nonlocal at
        number = 0
        for shift in range(0, 70, 7):
            byte = data[at]
            at += 1
            number |= (byte & 0x7F) << shift
            if byte < 128:
                return number
        raise ValueError("Overlong protobuf varint")
    while at < len(data):
        tag = vint()
        number, kind = tag >> 3, tag & 7
        if kind == 0:
            yield number, vint()
        else:
            size = vint() if kind == 2 else {1: 8, 5: 4}[kind]
            if size > len(data) - at:
                raise ValueError("Truncated protobuf field")
            yield number, data[at:at + size]
            at += size

def text(value):
    return bytes(value).decode("utf-8")

def inspect(path, expected):
    raw = path.read_bytes()
    if hashlib.sha256(raw).hexdigest() != expected:
        raise ValueError("ONNX SHA256 mismatch")
    domains = Counter()
    nodes = Counter()
    tensor_types = Counter()
    names = {}
    metadata = {}
    opsets = {}

    def tensor(fields):
        for no, value in wire(fields):
            if no == 13 or (no == 14 and value != 0):
                raise ValueError("ONNX external tensor reference")
            if no == 2:
                tensor_types[value] += 1

    def graph(fields, nested=False):
        for no, value in wire(fields):
            if no == 1:
                attrs = []
                op = domain = ""
                for nf, nv in wire(value):
                    if nf == 4:
                        op = text(nv)
                    elif nf == 7:
                        domain = text(nv)
                    elif nf == 5:
                        attrs.append(nv)
                if domain not in ("", "ai.onnx", "com.microsoft"):
                    raise ValueError(f"Unapproved ONNX operator domain {domain}")
                if domain == "com.microsoft" and op not in {"MatMulIntegerToFloat", "DynamicQuantizeMatMul", "DynamicQuantizeLSTM"}:
                    raise ValueError(f"Unapproved ORT built-in operator {op}")
                domains[domain or "ai.onnx"] += 1
                nodes[op] += 1
                for attr in attrs:
                    for af, av in wire(attr):
                        if af in (5, 10):
                            tensor(av)
                        elif af in (6, 11):
                            graph(av, nested=True)
                        elif af in (22, 23):
                            raise ValueError("Unexpected sparse tensor")
            elif no == 5:
                tensor(value)
            elif no == 15:
                raise ValueError("Unexpected sparse initializer")
            elif no in (11, 12) and not nested:
                fields = dict(wire(value))
                names.setdefault(no, []).append(text(fields[1]))

    for no, value in wire(memoryview(raw)):
        if no == 7:
            graph(value)
        elif no in (20, 25, 26):
            raise ValueError("Unexpected training functions or device configuration")
        elif no == 8:
            fields = dict(wire(value))
            opsets[text(fields.get(1, b"")) or "ai.onnx"] = fields[2]
        elif no == 14:
            fields = dict(wire(value))
            metadata[text(fields[1])] = text(fields[2])
    if not domains or "n_speakers" not in metadata or metadata["sample_rate"] != "24000":
        raise ValueError("Kokoro inputs or sample rate are missing")
    if names[11] != ["tokens", "style", "speed"] or names[12] != ["audio", "onnx::Shape_3411"]:
        raise ValueError(f"Unexpected Kokoro model I/O {names}")
    return dict(sha256=expected, bytes=len(raw), domains=dict(domains), nodes=dict(nodes),
                tensor_types=dict(tensor_types), opsets=opsets, inputs=names[11], outputs=names[12],
                metadata=metadata)

def voices(path, speakers):
    data = path.read_bytes()
    if len(data) != speakers * 510 * 256 * 4:
        raise ValueError("Voice bank dimensions disagree with model metadata")
    lo, hi = float("inf"), -float("inf")
    for (v,) in struct.iter_unpack("<f", data):
        lo, hi = min(v, lo), max(v, hi)
        if not -100 < v < 100:
            raise ValueError("Nonfinite or out-of-range style value")
    return dict(sha256=hashlib.sha256(data).hexdigest(), shape=[speakers, 510, 1, 256],
                bytes=len(data), minimum=lo, maximum=hi)

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("model", type=Path)
    parser.add_argument("sha256")
    parser.add_argument("voices", type=Path)
    args = parser.parse_args()
    record = inspect(args.model, args.sha256)
    record["voiceBank"] = voices(args.voices, int(record["metadata"]["n_speakers"]))
    print(json.dumps(record, indent=2, ensure_ascii=False))

if __name__ == "__main__":
    main()
