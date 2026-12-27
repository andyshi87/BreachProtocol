import os, struct, sys, io, zipfile
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
root = r'D:\图形资产\MW67\blender+ue地图模型文件'
blends = []
zips = []
for d in sorted(os.listdir(root)):
    dp = os.path.join(root, d)
    if not os.path.isdir(dp): continue
    for fn in sorted(os.listdir(dp)):
        p = os.path.join(dp, fn)
        if fn.lower().endswith('.blend'): blends.append(p)
        elif fn.lower().endswith('.zip'): zips.append(p)
print('=== BLEND 头部与块遍历前 8 块 ===')
for p in blends:
    sz = os.path.getsize(p)
    with open(p, 'rb') as f:
        head = f.read(12)
        print(f'{os.path.basename(p)} size={sz/1073741824:.2f}GB head={head!r}')

print('\n=== ZIP 中央目录（不读数据流）===')
for p in zips:
    print(f'--- {os.path.basename(p)} ({os.path.getsize(p)/1073741824:.2f} GB) ---')
    try:
        with zipfile.ZipFile(p) as z:
            infos = z.infolist()
            print('条目总数:', len(infos))
            ext = {}
            total = 0
            for i in infos:
                e = os.path.splitext(i.filename)[1].lower() or '(无扩展名)'
                ext[e] = ext.get(e, 0) + 1
                total += i.file_size
            print('解压总大小 GB:', round(total/1073741824, 2), '扩展名:', dict(sorted(ext.items(), key=lambda kv: -kv[1])))
            for i in sorted(infos, key=lambda x: -x.file_size)[:15]:
                print(f'   {i.file_size/1048576:10.1f} MB | {i.filename}')
    except Exception as e:
        print('zip 读取失败:', repr(e))
