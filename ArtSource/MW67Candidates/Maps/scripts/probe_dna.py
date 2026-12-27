import os, struct, sys, io, time
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')

def find_dna(path):
    with open(path, 'rb') as f:
        head = f.read(12)
        assert head.startswith(b'BLENDER'), head
        ptr8 = head[7:8] == b'-'
        endian = '<' if head[8:9] == b'v' else '>'
        while True:
            bh = f.read(24)
            if len(bh) < 24: return None, None, 0
            code, size, old, sdna, count = struct.unpack(endian+'4siQii', bh)
            if code == b'DNA1':
                dna = f.read(size)
                return dna, endian, size
            if code == b'ENDB':
                return None, endian, -1
            f.seek(size, 1)

def parse_dna(dna, endian):
    # SDNA NAME TYPE TLEN STRC
    pos = 0
    assert dna[0:4] == b'SDNA'
    pos = 4
    assert dna[pos:pos+4] == b'NAME'
    pos += 4
    n_names = struct.unpack_from(endian+'i', dna, pos)[0]; pos += 4
    names = []
    for _ in range(n_names):
        e = dna.index(b'\x00', pos)
        names.append(dna[pos:e].decode('ascii', 'replace'))
        pos = e + 1
    pos = (pos + 3) & ~3
    assert dna[pos:pos+4] == b'TYPE'; pos += 4
    n_types = struct.unpack_from(endian+'i', dna, pos)[0]; pos += 4
    types = []
    for _ in range(n_types):
        e = dna.index(b'\x00', pos)
        types.append(dna[pos:e].decode('ascii', 'replace'))
        pos = e + 1
    pos = (pos + 3) & ~3
    assert dna[pos:pos+4] == b'TLEN'; pos += 4
    tlen = list(struct.unpack_from(endian+f'{n_types}H', dna, pos))
    pos += n_types*2
    pos = (pos + 3) & ~3
    assert dna[pos:pos+4] == b'STRC'; pos += 4
    n_strc = struct.unpack_from(endian+'i', dna, pos)[0]; pos += 4
    raw = []
    for _ in range(n_strc):
        t_idx, n_fields = struct.unpack_from(endian+'HH', dna, pos); pos += 4
        fields = []
        for _ in range(n_fields):
            ft, fn = struct.unpack_from(endian+'HH', dna, pos); pos += 4
            fields.append((ft, fn))
        raw.append((t_idx, fields))
    # Build struct layouts
    # parse name into base name and array suffix [n] or [n][m]
    import re
    def arr_dims(name):
        dims = [int(x) for x in re.findall(r'\[(\d+)\]', name)]
        base = re.sub(r'\[.*\]', '', name)
        return base, dims
    name_index = {}
    for i, n in enumerate(names):
        name_index.setdefault(n, i)
    structs = {}
    # map type name -> struct index
    for si, (t_idx, fields) in enumerate(raw):
        tname = types[t_idx]
        structs[tname] = (si, fields)
    cache = {}
    def calc_size(tname, depth=0):
        if depth > 12: return 0
        if tname not in structs:
            # primitive type
            ti = types.index(tname) if tname in types else -1
            return tlen[ti] if ti >= 0 else 0
        if tname in cache: return cache[tname]
        _, fields = structs[tname]
        total = 0
        for ft, fn in fields:
            base, dims = arr_dims(names[fn])
            sz = calc_size(types[ft], depth+1)
            for d in dims: sz *= d
            total += sz
        cache[tname] = total
        return total
    def layout(tname, base=0, prefix='', depth=0, out=None):
        if out is None: out = {}
        if depth > 10: return out
        si, fields = structs[tname]
        off = base
        for ft, fn in fields:
            nm = names[fn]
            base_name, dims = arr_dims(nm)
            sub = types[ft]
            path = nm if not prefix else prefix + '.' + nm
            sz = calc_size(sub)
            cnt = 1
            for d in dims: cnt *= d
            if not dims and sub in structs:
                layout(sub, off, path, depth+1, out)
            elif dims and sub in structs:
                out[path] = (off, sub, cnt, sz)  # array of structs
            else:
                out[path] = (off, sub, cnt, sz)
            off += sz * cnt
        return out
    return dict(names=names, types=types, tlen=tlen, raw=raw, structs=structs,
                calc_size=calc_size, layout=layout)

p = r'D:\图形资产\MW67\blender+ue地图模型文件\巴克什\巴克什.blend'
t0 = time.time()
dna, endian, sz = find_dna(p)
print('DNA1 size:', sz, 'found in', round(time.time()-t0, 2), 's')
d = parse_dna(dna, endian)
for tn in ['Object', 'Mesh', 'Material', 'Image']:
    print(tn, 'size=', d['calc_size'](tn), 'struct exists=', tn in d['structs'])
for tn in ['Object', 'Mesh']:
    lay = d['layout'](tn)
    print(f'--- {tn} key fields ---')
    for k in d['layout'](tn):
        if k in ('id.name', 'id.name[66]', 'type', 'obtype', 'loc', 'loc[3]', 'scale', 'scale[3]', 'data', 'totvert', 'totedge', 'totpoly', 'totloop', 'totface', 'totrim', 'materials') or k.startswith('id.') or k.startswith('loc') or k.startswith('scale') or k.startswith('bound'):
            print('  ', k, d['layout'](tn)[k])
print('all top Object keys sample:', list(d['layout']('Object').keys())[:60])
