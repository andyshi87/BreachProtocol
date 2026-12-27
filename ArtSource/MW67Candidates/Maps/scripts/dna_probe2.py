import struct, sys, io, re
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', write_through=True)
dna = open(r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps\scripts\航天基地地图_dna.bin', 'rb').read()
assert dna[:4] == b'SDNA' and dna[4:8] == b'NAME'
pos = 8
n_names = struct.unpack_from('<i', dna, pos)[0]; pos += 4
names = []
for _ in range(n_names):
    e = dna.index(b'\0', pos); names.append(dna[pos:e].decode('latin1')); pos = e+1
pos = (pos + 3) & ~3
assert dna[pos:pos+4] == b'TYPE'; pos += 4
n_types = struct.unpack_from('<i', dna, pos)[0]; pos += 4
types = []
for _ in range(n_types):
    e = dna.index(b'\0', pos); types.append(dna[pos:e].decode('latin1')); pos = e+1
pos = (pos + 3) & ~3
assert dna[pos:pos+4] == b'TLEN'; pos += 4
tlen = struct.unpack_from(f'<{n_types}H', dna, pos); pos += n_types*2
pos = (pos + 3) & ~3
assert dna[pos:pos+4] == b'STRC'; pos += 4
n_strc = struct.unpack_from('<i', dna, pos)[0]; pos += 4
raw = []
for _ in range(n_strc):
    t_idx, nf = struct.unpack_from('<HH', dna, pos); pos += 4
    fields = [struct.unpack_from('<HH', dna, pos + i*4) for i in range(nf)]
    pos += nf*4
    raw.append((t_idx, fields))
print('names', n_names, 'types', n_types, 'strc', n_strc)
type_index = {t: i for i, t in enumerate(types)}
name_index = {n: i for i, n in enumerate(names)}
struct_by_name = {types[t_idx]: si for si, (t_idx, _) in enumerate(raw)}
def arr_dims(name):
    dims = [int(x) for x in re.findall(r'\[(\d+)\]', name)]
    return re.sub(r'\[.*\]', '', name), dims
prim_size = {}
for t, i in type_index.items():
    if t not in struct_by_name:
        prim_size[t] = tlen[i]
size_memo = {}
def ssize(t, stack=()):
    if t in size_memo: return size_memo[t]
    if t not in struct_by_name: return prim_size.get(t, 0)
    if t in stack: return 0
    _, fields = raw[struct_by_name[t]]
    total = 0
    for ft, fn in fields:
        nm = names[fn]
        base, dims = arr_dims(nm)
        st = types[ft]
        sz = ssize(st, stack + (t,))
        for d in dims: sz *= d
        total += sz
    size_memo[t] = total
    return total
def direct(type_name):
    _, fields = raw[struct_by_name[type_name]]
    off = 0; out = {}
    for ft, fn in fields:
        nm = names[fn]
        base, dims = arr_dims(nm)
        st = types[ft]
        cnt = 1
        for d in dims: cnt *= d
        sz = ssize(st) * cnt
        out[base] = (off, sz, st, dims)
        off += sz
    return out, off
def find(type_name, base_field):
    off, sz, st, dims = direct(type_name)[base_field]
    return off, sz, st, dims
for s in ['Object', 'ID', 'Mesh', 'Material']:
    print('===', s, 'size=', ssize(s), '===')
    d, tot = direct(s)
    print(' fields:', len(d))
    for k in ['id','name','type','obtype','loc','scale','rot','mat','obmat','data','totvert','totedge','totpoly','totloop','totface','materials','mode','body_type']:
        if k in d: print('  ', k, d[k])
print('id.name', find('Object', 'id'), find('ID', 'name'))
print('data', find('Object', 'data'), 'type', find('Object', 'type'), 'loc', find('Object', 'loc'))

