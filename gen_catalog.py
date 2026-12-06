# -*- coding: utf-8 -*-
"""重新生成 geekhub-tools catalog.json：从各工具 tool.md 读取 icon 等元数据"""
import os, re, json

ROOT = os.path.dirname(os.path.abspath(__file__))          # geekhub-tools-repo
TOOLS = os.path.join(ROOT, 'tools')

def parse_frontmatter(path):
    try:
        text = open(path, encoding='utf-8', errors='ignore').read()
    except Exception:
        return {}, ''
    m = re.match(r'^\ufeff?---\s*\n(.*?)\n---\s*\n?(.*)$', text, re.S)
    if not m:
        return {}, text
    fm, body = m.group(1), m.group(2)
    meta = {}
    for line in fm.splitlines():
        if ':' not in line:
            continue
        k, v = line.split(':', 1)
        meta[k.strip()] = v.strip()
    return meta, body

catalog = []
for cat in sorted(os.listdir(TOOLS)):
    catdir = os.path.join(TOOLS, cat)
    if not os.path.isdir(catdir):
        continue
    # 分类元数据（category.md）：图标/名称/描述，供工具类页面分类导航使用
    cm, _ = parse_frontmatter(os.path.join(catdir, 'category.md'))
    tools = []
    for tool in sorted(os.listdir(catdir)):
        tooldir = os.path.join(catdir, tool)
        if not os.path.isdir(tooldir):
            continue
        md = os.path.join(tooldir, 'tool.md')
        meta, body = parse_frontmatter(md) if os.path.isfile(md) else ({}, '')
        files = os.listdir(tooldir)
        exe = next((f for f in files if f.lower().endswith('.exe')), '')
        # exe 优先取与工具同名的
        same = [f for f in files if f.lower() == (tool + '.exe').lower()]
        if same:
            exe = same[0]
        desc = meta.get('description', '') or '（未提供描述）'
        tags_raw = meta.get('tags', '')
        tags = [t for t in re.split(r'[,，]', tags_raw.strip('[]')) if t.strip()] if tags_raw else []
        tools.append({
            'name': meta.get('name', tool) or tool,
            'dir': tool,
            'description': desc,
            'tags': tags,
            'exe': exe,
            'icon': meta.get('icon', '') or '🧰',
            'category': cat,
            'version': meta.get('version', '') or '1.0.0',
        })
    if tools:
        catalog.append({'category': cat, 'tools': tools,
                        'name': cm.get('name', '') or cat,
                        'icon': cm.get('icon', '') or '📦',
                        'description': cm.get('description', '') or '',
                        'order': cm.get('order', '')})

total = sum(len(c['tools']) for c in catalog)
out = {'total': total, 'total_tools': total, 'categories': len(catalog), 'catalog': catalog}
with open(os.path.join(ROOT, 'catalog.json'), 'w', encoding='utf-8') as f:
    json.dump(out, f, ensure_ascii=False, separators=(',', ':'))

# 同时生成全量文件清单（供在线安装器免 API 下载工具文件）：[[path, sha], ...]
import subprocess, zipfile, glob
ls = subprocess.run(['git', 'ls-tree', '-r', 'HEAD', '--', 'tools/'],
                    capture_output=True, text=True).stdout.splitlines()
files = []
for line in ls:
    meta, path = line.split('\t', 1)
    parts = meta.split()
    if parts[1] == 'blob':
        files.append([path, parts[2]])
with open(os.path.join(ROOT, 'tools-files.json'), 'w', encoding='utf-8') as f:
    json.dump({'count': len(files), 'files': files}, f, ensure_ascii=False, separators=(',', ':'))
print('tools-files.json: %d 文件' % len(files))

# 分类 zip 包（jsDelivr 屏蔽 exe 单文件分发，zip 不受限）：packages/<分类>.zip
# 包内路径 = <分类>/<工具>/<文件>（不含 tools/ 前缀，解压即落到 resources/tools/）
pkg_dir = os.path.join(ROOT, 'packages')
os.makedirs(pkg_dir, exist_ok=True)
for c in catalog:
    cat = c['category']
    zp = os.path.join(pkg_dir, cat + '.zip')
    with zipfile.ZipFile(zp, 'w', zipfile.ZIP_DEFLATED) as z:
        # 分类元数据一并打包：新设备安装后分类图标/名称不丢失
        cm_path = os.path.join(TOOLS, cat, 'category.md')
        if os.path.isfile(cm_path):
            z.write(cm_path, os.path.relpath(cm_path, TOOLS))
        for t in c['tools']:
            tdir = os.path.join(TOOLS, cat, t['dir'])
            for dp, _, fs in os.walk(tdir):
                for fn in fs:
                    fp = os.path.join(dp, fn)
                    z.write(fp, os.path.relpath(fp, TOOLS))
    c['package'] = 'packages/' + cat + '.zip'
    c['packageMB'] = round(os.path.getsize(zp) / 1048576, 1)

# 重新写 catalog（带 package 信息）
out = {'total': total, 'total_tools': total, 'categories': len(catalog), 'catalog': catalog}
with open(os.path.join(ROOT, 'catalog.json'), 'w', encoding='utf-8') as f:
    json.dump(out, f, ensure_ascii=False, separators=(',', ':'))
pmb = sum(c['packageMB'] for c in catalog)
print('分类包: %d 个, 共 %.1f MB' % (len(catalog), pmb))

icons = {}
for c in catalog:
    for t in c['tools']:
        icons[t['icon']] = icons.get(t['icon'], 0) + 1
print('工具总数:', total, '| 分类:', len(catalog))
print('不同图标数:', len(icons), '| 分布前12:', sorted(icons.items(), key=lambda x: -x[1])[:12])
print('catalog 大小: %.1f KB' % (os.path.getsize(os.path.join(ROOT, 'catalog.json')) / 1024))
