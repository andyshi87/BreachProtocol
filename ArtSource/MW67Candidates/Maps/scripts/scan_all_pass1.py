import os, struct, time, json, glob
sys_out = r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps\scripts'
root = r'D:\图形资产\MW67\blender+ue地图模型文件'
files = []
for d in sorted(os.listdir(root)):
    dp = os.path.join(root, d)
    for fn in os.listdir(dp):
        if fn.lower().endswith('.blend'):
            files.append(os.path.join(dp, fn))

def scan(path, out_prefix):
    fsize = os.path.getsize(path)
    with open(path, 'rb', buffering=0) as f:
        head = f.read(12)
        ptr8 = head[7:8] == b'-'
        endian = '<' if head[8:9] == b'v' else '>'
        fmt = endian + ('4siQii' if ptr8 else '4siiii')
        hsize = 24 if ptr8 else 20
        stats = {}
        dna = None
        blocks = 0
        max_block = 0; max_code = b''
        pos = 12
        t0 = time.time()
        while pos + hsize <= fsize:
            bh = f.read(hsize)
            if len(bh) < hsize: break
            code, size, old, sdna, count = struct.unpack(fmt, bh)
            pos += hsize
            blocks += 1
            if code not in stats: stats[code] = [0, 0]
            stats[code][0] += 1; stats[code][1] += size
            if size > max_block: max_block, max_code = size, code
            if code == b'DNA1':
                dna = f.read(size) if size <= 64*1024*1024 else None
                break
            pos += size
            if pos > fsize: break
            f.seek(pos)
        elapsed = round(time.time()-t0, 2)
        # save dna
        if dna:
            open(os.path.join(sys_out, out_prefix + '_dna.bin'), 'wb').write(dna)
        summary = {
            'file': os.path.basename(path), 'size_gb': round(fsize/1073741824, 2),
            'blocks': blocks, 'scan_seconds': elapsed, 'dna_size': len(dna) if dna else None,
            'codes': {c.decode('latin1','replace'): v for c, v in stats.items() if c in (b'OB\x00\x00', b'ME\x00\x00', b'MA\x00\x00', b'IM\x00\x00', b'GR\x00\x00', b'CA\x00\x00', b'SC\x00\x00', b'NT\x00\x00', b'LA\x00\x00', b'CU\x00\x00', b'COL\x00\x00'[:4], b'col\x00', b'DATA', b'DNA1')},
            'max_block': [max_code.decode('latin1','replace'), max_block]
        }
        print(os.path.basename(path), json.dumps({k:v for k,v in summary.items() if k not in ('codes','file')}, ensure_ascii=False), flush=True)
        print('  codes:', {k: v[0] for k, v in list(summary['codes'].items())}, flush=True)
        return summary

all_summary = []
for p in files:
    name = os.path.splitext(os.path.basename(p))[0]
    try:
        s = scan(p, name)
        all_summary.append(s)
    except Exception as e:
        print('ERROR', p, repr(e), flush=True)
json.dump(all_summary, open(os.path.join(sys_out, 'pass1_stats.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=2)
print('ALL DONE', flush=True)
