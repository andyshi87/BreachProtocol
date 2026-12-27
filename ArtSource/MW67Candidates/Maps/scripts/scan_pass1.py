import os, struct, sys, time

def scan(path):
    fsize = os.path.getsize(path)
    with open(path, 'rb', buffering=0) as f:
        head = f.read(12)
        ptr8 = head[7:8] == b'-'
        endian = '<' if head[8:9] == b'v' else '>'
        fmt = endian + ('4siQii' if ptr8 else '4siiii')
        hsize = 24 if ptr8 else 20
        print('header', head, 'hsize', hsize, flush=True)
        stats = {}
        dna = None
        blocks = 0
        max_block = 0
        max_code = None
        pos = 12
        last_codes = []
        t0 = time.time()
        while pos + hsize <= fsize:
            bh = f.read(hsize)
            if len(bh) < hsize:
                print('short header at', pos, flush=True); break
            code, size, old, sdna, count = struct.unpack(fmt, bh)
            pos += hsize
            blocks += 1
            if code not in stats: stats[code] = [0, 0]
            stats[code][0] += 1
            stats[code][1] += size
            if size > max_block:
                max_block = size; max_code = code
            if code == b'DNA1':
                print('FOUND DNA1 size=', size, 'sdna=', sdna, 'count=', count, 'pos=', pos, flush=True)
                if size > 64*1024*1024:
                    print('DNA1 too big, refuse read', flush=True)
                else:
                    dna = f.read(size)
                break
            if blocks <= 12:
                print('  block', blocks, code, size, 'sdna', sdna, 'count', count, flush=True)
            pos += size
            if pos > fsize:
                print('overshoot at block', blocks, 'pos', pos, 'fsize', fsize, 'code', code, 'size', size, flush=True); break
            f.seek(pos)
            if blocks % 50000 == 0:
                print('  progress blocks', blocks, 'pos GB', round(pos/1073741824, 2), 'elapsed', round(time.time()-t0, 1), flush=True)
        print('done blocks=', blocks, 'pos=', pos, 'fsize=', fsize, 'elapsed', round(time.time()-t0, 2), 's', flush=True)
        print('max block:', max_code, max_block, 'bytes', flush=True)
        print('top codes:', sorted([(c.decode('latin1', 'replace'), v[0], v[1]) for c, v in stats.items()], key=lambda x: -x[2])[:18], flush=True)
        return dna

p = r'D:\图形资产\MW67\blender+ue地图模型文件\航天基地\航天基地地图.blend'
dna = scan(p)
print('DNA len:', len(dna) if dna else None, flush=True)
if dna:
    open(r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps\scripts\dna_space.bin', 'wb').write(dna)
