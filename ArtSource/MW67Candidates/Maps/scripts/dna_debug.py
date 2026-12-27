import struct, re, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', write_through=True)
dna = open(r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps\scripts\航天基地地图_dna.bin', 'rb').read()
END='<'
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
print('first 20 types:', list(zip(types[:20], tlen[:20])))
print('Object si:', sidx.get('Object'), 'fields count:', len(raw[sidx['Object']][1]) if 'Object' in sidx else None)
si=sidx['Object']
for i,(ft,fn) in enumerate(raw[si][1][:35]):
    print(i, repr(types[ft]), '|', repr(names[fn]), '| tlen[ft]=', tlen[ft])
