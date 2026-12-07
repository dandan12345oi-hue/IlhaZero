"""Read-only ZIP salvage inventory. Does not execute or export payloads."""
import argparse, csv, pathlib, re, struct, zlib

def catalog(path):
    data=pathlib.Path(path).read_bytes()
    for m in re.finditer(b'PK\x03\x04',data):
        o=m.start()
        if o+30>len(data):continue
        ver,flags,method,_,_,crc,cs,us,nl,xl=struct.unpack_from('<HHHHHIIIHH',data,o+4)
        if not(10<=ver<=63 and method in (0,8) and 0<nl<1024 and o+30+nl+xl<=len(data)):continue
        try:name=data[o+30:o+30+nl].decode('utf8')
        except UnicodeDecodeError:continue
        if any(ord(c)<32 for c in name):continue
        start=o+30+nl+xl
        if flags&9:
            yield name,us,'','unsupported flags'
            continue
        if start+cs>len(data):
            yield name,us,'','truncated'
            continue
        try:
            raw=data[start:start+cs]
            if method==8:raw=zlib.decompress(raw,-15)
            status='CRC OK' if len(raw)==us and zlib.crc32(raw)==crc else 'CRC/size mismatch'
            yield name,us,raw[:16].hex(),status
        except zlib.error:
            yield name,us,'','decompression failure'

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('apk');p.add_argument('out');a=p.parse_args()
    rows=list(catalog(a.apk))
    with open(a.out,'w',newline='',encoding='utf8') as f:
        w=csv.writer(f);w.writerow(['path','uncompressed_bytes','first_16_bytes_hex','status']);w.writerows(rows)
    print(f'{sum(r[-1]=="CRC OK" for r in rows)}/{len(rows)} entradas CRC OK')
