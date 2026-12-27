import os, struct, re, sys, io, json, time, math
from collections import Counter, defaultdict
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', write_through=True)

ROOT = r'D:\图形资产\MW67\blender+ue地图模型文件'
OUT = r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps'
DATA = os.path.join(OUT, 'data')
DNADIR = os.path.join(OUT, 'scripts')
os.makedirs(DATA, exist_ok=True)

TYPE_NAMES = {0:'EMPTY',1:'MESH',2:'CURVE',3:'SURF',4:'FONT',5:'MBALL',10:'LAMP',11:'CAMERA',12:'SPEAKER',13:'LIGHT_PROBE',25:'GPENCIL',79:'ARMATURE'}

def load_dna_file(path):
    dna = open(path, 'rb').read()
    p = 8
    nn = struct.unpack_from('<i', dna, p)[0]; p += 4
    names = []
    for _ in range(nn):
        e = dna.index(b'\0', p); names.append(dna[p:e].decode('latin1')); p = e + 1
    p = (p + 3) & ~3; p += 4
    nt = struct.unpack_from('<i', dna, p)[0]; p += 4
    types = []
    for _ in range(nt):
        e = dna.index(b'\0', p); types.append(dna[p:e].decode('latin1')); p = e + 1
    p = (p + 3) & ~3; p += 4
    tl = struct.unpack_from(f'<{nt}H', dna, p); p += nt * 2
    p = (p + 3) & ~3; p += 4
    ns = struct.unpack_from('<i', dna, p)[0]; p += 4
    raw = []
    for _ in range(ns):
        ti, nf = struct.unpack_from('<HH', dna, p); p += 4
        fs = [struct.unpack_from('<HH', dna, p + i * 4) for i in range(nf)]
        p += nf * 4
        raw.append((ti, fs))
    return names, types, tl, raw

def direct_fields(names, types, tl, raw, struct_name):
    sidx = {types[t]: i for i, (t, _) in enumerate(raw)}
    if struct_name not in sidx: return {}
    ti, fs = raw[sidx[struct_name]]
    off = 0; out = {}
    for ft, fn in fs:
        nm = names[fn]
        if nm.startswith('*') or nm.startswith('(*'):
            sz = 8
        else:
            d = 1
            for x in re.findall(r'\[(\d+)\]', nm): d *= int(x)
            sz = tl[ft] * d
        base = re.sub(r'\[.*\]', '', nm.lstrip('*'))
        out[base] = off
        off += sz
    return out

def is_generic(name):
    # Blender auto names look like OB + 32 hex chars or with .001
    n = name
    if n.startswith(('Cube','Sphere','Cylinder','Plane','Circle','Empty','Light','Camera','Suzanne','Bezier','Text','Nurbs','Icosphere','Torus','Cone')) and (len(n) <= 12 or (len(n) > 4 and n[-4:-3] == '.')):
        return True
    if re.fullmatch(r'[0-9A-Fa-f]{16,40}(\.[0-9]+)?', n):
        return True
    return False

def scan_file(blend_path, dna_path, tag):
    t0 = time.time()
    fsize = os.path.getsize(blend_path)
    names_dna, types_dna, tl_dna, raw_dna = load_dna_file(dna_path)
    obj_off = direct_fields(names_dna, types_dna, tl_dna, raw_dna, 'Object')
    mesh_off = direct_fields(names_dna, types_dna, tl_dna, raw_dna, 'Mesh')
    # verify offsets from previously derived layout
    O_NAME = obj_off['id'] + direct_fields(names_dna, types_dna, tl_dna, raw_dna, 'ID')['name']
    O_TYPE = obj_off['type']; O_LOC = obj_off['loc']; O_SIZE = obj_off['size']; O_DATA = obj_off['data']
    M_VERT = mesh_off['totvert']; M_POLY = mesh_off['totpoly']
    meshes = {}
    meshes_by_addr = {}
    objects = []
    type_hist = Counter()
    block_stats = Counter()
    with open(blend_path, 'rb', buffering=0) as f:
        head = f.read(12)
        endian = '<' if head[8:9] == b'v' else '>'
        pos = 12
        while pos + 24 <= fsize:
            bh = f.read(24)
            if len(bh) < 24: break
            code, size, old, sdna, count = struct.unpack(endian + '4siQii', bh)
            pos += 24
            if code == b'ME\x00\x00' and size >= 260 and count == 1:
                d = f.read(260)
                verts = struct.unpack_from('<i', d, M_VERT)[0]
                polys = struct.unpack_from('<i', d, M_POLY)[0]
                meshes_by_addr[old] = (verts, polys)
                pos += 260
                if size > 260: f.seek(pos + size - 260); pos += size
                else: pass
            elif code == b'OB\x00\x00' and count > 0:
                if size > 8 * 1024 * 1024:
                    print('  skip big OB block', size, flush=True)
                    f.seek(pos + size); pos += size; continue
                data = f.read(size)
                pos += size
                item_size = size // count
                if item_size != 1160:
                    print('  unexpected OB item size', item_size, 'count', count, 'block', size, flush=True)
                read_len = min(item_size, size)
                for i in range(count):
                    base = i * item_size
                    if base + 106 > len(data): break
                    raw_name = data[base + O_NAME: base + O_NAME + 66]
                    nm = raw_name.split(b'\0', 1)[0].decode('ascii', 'replace')
                    if len(nm) >= 2 and nm[:2] in ('OB',): nm = nm[2:]
                    otype = struct.unpack_from('<h', data, base + O_TYPE)[0]
                    data_ptr = struct.unpack_from('<Q', data, base + O_DATA)[0]
                    lx, ly, lz = struct.unpack_from('<3f', data, base + O_LOC)
                    sx, sy, sz = struct.unpack_from('<3f', data, base + O_SIZE)
                    objects.append((nm, otype, data_ptr, round(lx, 3), round(ly, 3), round(lz, 3), round(sx, 3), round(sy, 3), round(sz, 3)))
                    type_hist[otype] += 1
                block_stats['OB'] += 1
            else:
                f.seek(pos + size); pos += size
            if code == b'DNA1':
                break
    # join mesh dims
    out_rows = []
    mesh_total_v = 0; mesh_total_p = 0
    named_samples = []
    for nm, otype, data_ptr, lx, ly, lz, sx, sy, sz in objects:
        verts, polys = meshes_by_addr.get(data_ptr, (0, 0))
        if otype == 1:
            mesh_total_v += verts; mesh_total_p += polys
        if verts > 0 or not is_generic(nm):
            out_rows.append({'name': nm, 'type': otype, 'x': lx, 'y': ly, 'z': lz, 'sx': sx, 'sy': sy, 'sz': sz, 'verts': verts, 'polys': polys})
        if not is_generic(nm) and otype == 1:
            named_samples.append((nm, lx, ly, lz, verts, polys))
    # summary
    named_count = len(named_samples)
    token_counter = Counter()
    for nm, *_ in named_samples:
        for tok in re.split(r'[_\-\s\.\[\]0-9]+', nm.upper()):
            if len(tok) >= 3: token_counter[tok] += 1
    top_named = sorted(named_samples, key=lambda x: (-x[5], -x[4]))[:40]
    # write all rows compactly
    out_jsonl = os.path.join(DATA, tag + '_objects.jsonl')
    with open(out_jsonl, 'w', encoding='utf-8') as w:
        for r in out_rows:
            w.write(json.dumps(r, ensure_ascii=False) + '\n')
    summary = {
        'tag': tag, 'file': os.path.basename(blend_path), 'size_gb': round(fsize / 1073741824, 2),
        'scan_seconds': round(time.time() - t0, 1),
        'object_blocks': block_stats['OB'], 'object_count': len(objects), 'mesh_blocks': len(meshes_by_addr),
        'type_hist': {TYPE_NAMES.get(k, str(k)): v for k, v in type_hist.most_common()},
        'named_mesh_objects': named_count, 'total_mesh_verts': mesh_total_v, 'total_mesh_polys': mesh_total_p,
        'top_tokens': token_counter.most_common(35),
        'top_named_by_polys': [{'name': n, 'loc': [x, y, z], 'verts': v, 'polys': p} for n, x, y, z, v, p in top_named],
        'rows_written': len(out_rows)
    }
    json.dump(summary, open(os.path.join(DATA, tag + '_summary.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=2)
    print(f"[{tag}] {fsize/1073741824:.2f}GB {round(time.time()-t0,1)}s objs={len(objects)} named_mesh={named_count} verts={mesh_total_v} polys={mesh_total_p} types={dict(type_hist)}", flush=True)
    print('  top tokens:', token_counter.most_common(12), flush=True)
    print('  top named:', [(n, p, x, y, z) for n,x,y,z,v,p in top_named[:6]], flush=True)

files = [
    ('巴克什', r'D:\图形资产\MW67\blender+ue地图模型文件\巴克什\巴克什.blend', os.path.join(DNADIR, '巴克什_dna.bin')),
    ('潮汐监狱主体', r'D:\图形资产\MW67\blender+ue地图模型文件\潮汐监狱\潮汐监狱主体区域.blend', os.path.join(DNADIR, '潮汐监狱主体区域_dna.bin')),
    ('潮汐监狱管道', r'D:\图形资产\MW67\blender+ue地图模型文件\潮汐监狱\潮汐监狱管道区域.blend', os.path.join(DNADIR, '潮汐监狱管道区域_dna.bin')),
    ('航天基地', r'D:\图形资产\MW67\blender+ue地图模型文件\航天基地\航天基地地图.blend', os.path.join(DNADIR, '航天基地地图_dna.bin')),
    ('长弓', r'D:\图形资产\MW67\blender+ue地图模型文件\长弓\长弓_0325215757.blend', os.path.join(DNADIR, '长弓_0325215757_dna.bin')),
    ('零号大坝', r'D:\图形资产\MW67\blender+ue地图模型文件\零号大坝\零号大坝.blend', os.path.join(DNADIR, '零号大坝_dna.bin')),
]
all_summaries = []
for tag, bp, dp in files:
    try:
        scan_file(bp, dp, tag)
    except Exception as e:
        import traceback; traceback.print_exc()
    all_summaries.append(tag)
json.dump({'processed': all_summaries}, open(os.path.join(OUT, 'map_candidates.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=2)
print('PASS2 DONE', flush=True)
