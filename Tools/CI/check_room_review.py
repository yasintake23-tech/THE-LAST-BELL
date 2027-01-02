"""Numeric guardrails for the six genuine phone-room PNGs; not art approval.
No image-processing dependencies. Unity RGB24/PNG files are decoded losslessly.
"""
import argparse
import json
import struct
import zlib
from pathlib import Path

FRAMES = ("0012", "0030", "0180", "0390", "0654", "mobile")


def png_rows(path):
    data = path.read_bytes()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"{path}: not a PNG")
    pos = 8
    payload = []
    w = h = channels = 0
    while pos + 12 <= len(data):
        n = struct.unpack_from(">I", data, pos)[0]
        kind = data[pos+4:pos+8]
        chunk = data[pos+8:pos+8+n]
        if len(chunk) != n or pos+12+n > len(data):
            raise ValueError(f"{path}: truncated chunk")
        if zlib.crc32(kind+chunk) != struct.unpack_from(">I", data, pos+8+n)[0]:
            raise ValueError(f"{path}: corrupt {kind!r}")
        pos += n+12
        if kind == b"IHDR":
            w,h,depth,typ,comp,filt,interlace = struct.unpack(">IIBBBBB", chunk)
            channels = {2:3, 6:4}.get(typ,0)
            if (w,h,depth,comp,filt,interlace) != (1920,1080,8,0,0,0) or not channels:
                raise ValueError(f"{path}: expected noninterlaced RGB/RGBA 1080p")
        elif kind == b"IDAT":
            payload.append(chunk)
        elif kind == b"IEND":
            break
    if not channels:
        raise ValueError(f"{path}: no header")
    raw = zlib.decompress(b"".join(payload))
    stride = w*channels
    if len(raw) != (stride+1)*h:
        raise ValueError(f"{path}: unexpected decoded size")
    prev = bytearray(stride)
    for y in range(h):
        p = y*(stride+1)
        mode = raw[p]
        row = bytearray(raw[p+1:p+1+stride])
        if mode == 1:
            for x in range(channels,stride):
                row[x] = (row[x]+row[x-channels]) & 255
        elif mode == 2:
            row = bytearray((a+b)&255 for a,b in zip(row,prev))
        elif mode == 3:
            for x in range(stride):
                a = row[x-channels] if x >= channels else 0
                row[x] = (row[x]+(a+prev[x])//2)&255
        elif mode == 4:
            for x in range(stride):
                a = row[x-channels] if x >= channels else 0
                b = prev[x]
                c = prev[x-channels] if x >= channels else 0
                pa,pb,pc = abs(b-c),abs(a-c),abs(a+b-2*c)
                pred = a if pa <= pb and pa <= pc else b if pb <= pc else c
                row[x] = (row[x]+pred)&255
        elif mode != 0:
            raise ValueError(f"{path}: unsupported filter {mode}")
        prev = row
        yield y,w,h,channels,row


def inspect(path):
    # Sample pixels on a 4x4 grid. Window ROI is the locked room camera's
    # upper center; the old defect was a nearly-solid black rectangle.
    total = clipped = count = 0
    dark = set()
    for y,w,h,ch,row in png_rows(path):
        if y%4:
            continue
        for x in range(0,w,4):
            r,g,b = row[x*ch:x*ch+3]
            lum = (.2126*r+.7152*g+.0722*b)/255
            count += 1
            total += lum
            clipped += lum > .98
            if .40*w <= x < .65*w and .12*h <= y < .40*h and max(r,g,b) <= 3:
                dark.add((x//4,y//4))
    rectangles = []
    while dark:
        seed=dark.pop()
        component=[seed]
        x0=x1=seed[0]
        y0=y1=seed[1]
        for x,y in component:
            x0,x1=min(x0,x),max(x1,x)
            y0,y1=min(y0,y),max(y1,y)
            for n in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
                if n in dark:
                    dark.remove(n)
                    component.append(n)
        width,height=x1-x0+1,y1-y0+1
        fill=len(component)/(width*height)
        if width >= 10 and height >= 8 and fill >= .90:
            rectangles.append({"x":x0*4,"y":y0*4,"width":width*4,"height":height*4,"fill":round(fill,3)})
    mean=total/count
    highlight=clipped/count
    problems=[]
    if mean < .17:
        problems.append("underexposed: mean luma below .17")
    if mean > .55 or highlight > .03:
        problems.append("overexposed: mean above .55 or more than 3% clipped")
    if rectangles:
        problems.append("nearly solid black rectangle in window")
    return {"mean_luma":round(mean,4),"clipped_fraction":round(highlight,4),
            "black_rectangles":rectangles,"problems":problems}


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("directory",type=Path)
    parser.add_argument("--report",type=Path)
    args=parser.parse_args()
    report={}
    for frame in FRAMES:
        path=args.directory/f"RealtimeOpening_room_{frame}.png"
        report[frame]=inspect(path)
        print(frame,json.dumps(report[frame],ensure_ascii=False))
    if args.report:
        args.report.parent.mkdir(parents=True,exist_ok=True)
        args.report.write_text(json.dumps(report,indent=2)+"\n")
    if any(x["problems"] for x in report.values()):
        raise SystemExit("Room visual guardrails FAILED (frames retained for review)")
    print("Room numerical guardrails PASSED; owner art review still required")


if __name__ == "__main__":
    main()
