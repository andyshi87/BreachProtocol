import struct, re, sys, io, os
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', write_through=True)
dna = open(r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps\scripts\航天基地地图_dna.bin', 'rb').read()
pos=8
n_names=struct.unpack_from('<i',dna,pos)[0]; pos+=4
names=[]
for _ in range(n_names):
    e=dna.index(b'\0',pos); names.append(dna[pos:e].decode('latin1')); pos=e+1
pos=(pos+3)&~3; pos+=4
n_types=struct.unpack_from('<i',dna,pos)[0]; pos+=4
types=[]
for _ in range(n_types):
    e=dna.index(b'\0',pos); types.append(dna[pos:e].decode('latin1')); pos=e+1
pos=(pos+3)&~3; pos+=4
tlen=struct.unpack_from(f'<{n_types}H',dna,pos); pos+=n_types*2
pos=(pos+3)&~3; pos+=4
n_strc=struct.unpack_from('<i',dna,pos)[0]; pos+=4
raw=[]
for _ in range(n_strc):
    t_idx,nf=struct.unpack_from('<HH',dna,pos); pos+=4
    fields=[struct.unpack_from('<HH',dna,pos+i*4) for i in range(nf)]; pos+=nf*4
    raw.append((t_idx,fields))
sidx={types[t]:si for si,(t,_) in enumerate(raw)}
print('Object si:', sidx['Object'], 'Mesh si:', sidx['Mesh'], 'ID si:', sidx['ID'])

def is_ptr(name): return name.startswith('*') or name.startswith('(*')
def dims_of(name):
    return [int(x) for x in re.findall(r'\[(\d+)\]', name)]
def calc_field_size(ft, fn, ptr=8):
    nm = names[fn]
    if is_ptr(nm):
        return ptr
    d = 1
    for x in dims_of(nm): d *= x
    ti = ft
    return tlen[ti] * d if types[ti] not in sidx else 0  # arrays of structs unlikely for key fields

def direct_fields(struct_name, ptr=8):
    si = sidx[struct_name]
    off = 0; out = {}
    for ft, fn in raw[si][1]:
        nm = names[fn]
        if is_ptr(nm):
            sz = ptr
        else:
            d = 1
            for x in dims_of(nm): d *= x
            sz = tlen[ft] * d
        base = nm.lstrip('*')
        base = re.sub(r'\[.*\]', '', base)
        out[base] = (off, sz, types[ft], names[fn])
        off += sz
    return out, off

for s in ['ID', 'Object', 'Mesh']:
    d, tot = direct_fields(s)
    print(f'=== {s} size={tot} ===')
    for k in ['id','name','type','obtype','loc','rot','scale','data','totvert','totpoly','totface','totloop','materials','mode','matrix_world','obmat']:
        if k in d: print('  ', k, d[k])

obj, obj_size = direct_fields('Object')
idd, id_size = direct_fields('ID')
mesh, mesh_size = direct_fields('Mesh')
print('object block expected size:', obj_size, 'sdna index Object:', sidx['Object'])

# find first OB block
p = r'D:\图形资产\MW67\blender+ue地图模型文件\航天基地\航天基地地图.blend'
with open(p, 'rb', buffering=0) as f:
    f.seek(12)
    for i in range(500000):
        bh = f.read(24)
        if len(bh) < 24: break
        code, size, old, sdna, count = struct.unpack('<4siQii', bh)
        if code == b'OB\x00\x00':
            data = f.read(min(size, 4096))
            print('found OB at block', i+1, 'size', size, 'sdna', sdna, 'count', count, 'first bytes', data[:32])
            id_name_off = obj['id'][0] + idd['name'][0]
            name_bytes = data[id_name_off:id_name_off+66]
            print('name raw:', name_bytes[:40])
            print('type off:', obj['type'][0], struct.unpack_from('<h', data, obj['type'][0]) if obj['type'][0]+2 <= len(data) else None)
            break
        f.seek(size, 1)
