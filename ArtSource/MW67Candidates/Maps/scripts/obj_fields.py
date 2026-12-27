import struct, re, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', write_through=True)
dna = open(r'G:\AI work\GAME\BreachProtocolUnity\ArtSource\MW67Candidates\Maps\scripts\航天基地地图_dna.bin', 'rb').read()
p=8
nn=struct.unpack_from('<i',dna,p)[0]; p+=4; names=[]
for _ in range(nn):
    e=dna.index(b'\0',p); names.append(dna[p:e].decode('latin1')); p=e+1
p=(p+3)&~3; p+=4; nt=struct.unpack_from('<i',dna,p)[0]; p+=4; types=[]
for _ in range(nt):
    e=dna.index(b'\0',p); types.append(dna[p:e].decode('latin1')); p=e+1
p=(p+3)&~3; p+=4; tl=struct.unpack_from(f'<{nt}H',dna,p); p+=nt*2
p=(p+3)&~3; p+=4; ns=struct.unpack_from('<i',dna,p)[0]; p+=4; raw=[]
for _ in range(ns):
    ti,nf=struct.unpack_from('<HH',dna,p); p+=4
    fs=[struct.unpack_from('<HH',dna,p+i*4) for i in range(nf)]; p+=nf*4; raw.append((ti,fs))
sidx={types[t]:i for i,(t,f) in enumerate(raw)}
ti,fs=raw[sidx['Object']]
off=0
for ft,fn in fs:
    nm=names[fn]
    if nm.startswith('*') or nm.startswith('(*'): sz=8
    else:
        d=1
        for x in re.findall(r'\[(\d+)\]', nm): d*=int(x)
        sz=tl[ft]*d
    if 560 <= off <= 740:
        print(off, sz, types[ft], nm)
    off+=sz
