import os, struct, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
p = r'D:\图形资产\MW67\blender+ue地图模型文件\ eram?'.replace(' eram?','')
p = r'D:\图形资产\MW67\blender+ue地图模型文件\巴克什\巴克什.blend'
with open(p, 'rb') as f:
    head = f.read(12)
    print('header', head)
    for i in range(16):
        bh = f.read(24)
        if len(bh) < 24:
            print('EOF at', i, len(bh)); break
        code, size, old, sdna, count = struct.unpack('<4siQii', bh)
        print(i, code, 'size=', size, 'old=', hex(old), 'sdna=', sdna, 'count=', count)
        if code in (b'ENDB',):
            break
        f.seek(size, 1)
