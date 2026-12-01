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
        })
    if tools:
        catalog.append({'category': cat, 'tools': tools})

total = sum(len(c['tools']) for c in catalog)
out = {'total': total, 'total_tools': total, 'categories': len(catalog), 'catalog': catalog}
with open(os.path.join(ROOT, 'catalog.json'), 'w', encoding='utf-8') as f:
    json.dump(out, f, ensure_ascii=False, separators=(',', ':'))

# 同时生成全量文件清单（供在线安装器免 API 下载工具文件）：[[path, sha], ...]
import subprocess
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

icons = {}
for c in catalog:
    for t in c['tools']:
        icons[t['icon']] = icons.get(t['icon'], 0) + 1
print('工具总数:', total, '| 分类:', len(catalog))
print('不同图标数:', len(icons), '| 分布前12:', sorted(icons.items(), key=lambda x: -x[1])[:12])
print('catalog 大小: %.1f KB' % (os.path.getsize(os.path.join(ROOT, 'catalog.json')) / 1024))
