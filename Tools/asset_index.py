"""Build a local, browsable index without moving Unity assets."""
import json
import os
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'TraCuuAssets'
FEATURES = ROOT / 'Assets' / '_SacredDrum'
ACTORS = {
    'Minh': 'Minh', 'Scarecrow': 'Bù nhìn', 'AshRat': 'Chuột Tro',
    'CuaDaHacThuy': 'Cua Đá Hắc Thủy', 'BronzeWarlord': 'Quỷ Trống Đồng',
    'ThuyAnh': 'Thủy Ảnh', 'WaterSpirit': 'Thủy linh', 'CoTrang': 'Cò trắng',
}
LEVELS = {
    'Level01_CanhDong': 'Map 1 · Cánh Đồng', 'Level02_GiengLang': 'Map 2 · Giếng Làng',
    'Level03_DinhLang': 'Map 3 · Đình Làng', 'Ending': 'Kết thúc',
}
SECTIONS = {
    '01_Core': '06 Dùng chung', '04_Systems': '06 Dùng chung',
    '05_UI': '04 Giao diện', '06_Audio': '03 Âm thanh', '07_VFX': '06 Dùng chung/VFX',
    '08_Shared': '06 Dùng chung', '09_Online': '09 Dữ liệu/Unity',
    '10_Editor': '08 Công cụ/Unity',
}


def classify(p):
    if p.parts[1] == 'Resources':
        if p.suffix in ('.ogg', '.mp3', '.wav'):
            return '03 Âm thanh/Nhạc nền'
        if p.name.startswith('Minh'):
            return '01 Nhân vật/Minh/Trang bị'
        if p.name.startswith('AshRat'):
            return '01 Nhân vật/Chuột Tro/Sprites'
        if p.name.startswith(('Lac', 'SoulHeart', 'SoulShard', 'BronzeFrame', 'BronzeSun')):
            return '04 Giao diện/Hình và bố cục'
        if 'FieldItems' in p.parts or p.name.startswith(('Coin', 'BronzeShard', 'DrumPiece', 'Straw.', 'Lantern')):
            return '05 Vật phẩm và kho'
        return '06 Dùng chung/Resources'
    section, *parts = p.parts[2:-1]
    if section == '02_Characters':
        actor = next((name for name in parts if name in ACTORS), None)
        if actor:
            parts = [ACTORS[actor], *parts[parts.index(actor)+1:]]
        group = '01 Nhân vật'
    elif section == '03_Levels':
        group = '02 Bản đồ'
        if parts:
            parts[0] = LEVELS.get(parts[0], parts[0])
    elif section == '04_Systems' and parts and parts[0] in ('Inventory', 'Equipment'):
        group = '05 Vật phẩm và kho'
    else:
        group = SECTIONS.get(section, '06 Dùng chung/' + section)
    return '/'.join([group, *parts])


def project_files():
    for folder, patterns, category in (
        ('Docs', ('*.md', '*.txt', '*.png'), '07 Tài liệu'),
        ('docs', ('*.md',), '07 Tài liệu/Báo cáo'),
        ('Tools', ('*.py', '*.html'), '08 Công cụ/Python và tra cứu'),
        ('supabase', ('README.md', 'migrations/*.sql'), '09 Dữ liệu/Supabase'),
        ('.', ('README.md', 'Packages/manifest.json', 'ProjectSettings/EditorBuildSettings.asset',
               'ProjectSettings/ProjectVersion.txt'), '10 Dự án'),
    ):
        base = ROOT / folder
        for pattern in patterns:
            files = base.glob(pattern) if folder in ('.', 'supabase') else base.rglob(pattern)
            for src in sorted(files):
                if src.is_file() and not src.is_symlink():
                    yield f'{category}/{src.relative_to(base)}', src.relative_to(ROOT)

    for directory in (FEATURES, ROOT / 'Assets' / 'Resources'):
        for src in sorted(directory.rglob('*')):
            if not src.is_file() or src.is_symlink() or src.suffix in ('.meta', '.json') or src.name.startswith('.'):
                continue
            p = src.relative_to(ROOT)
            yield classify(p) + '/' + src.name, p


def main():
    links = {}
    for link, p in project_files():
        if link in links:
            raise ValueError(f'Trùng liên kết: {link}')
        links[link] = p.as_posix()

    OUT.mkdir(exist_ok=True)
    manifest = OUT / '.links.json'
    previous = json.loads(manifest.read_text()) if manifest.exists() else {}
    for key, src in previous.items():
        path = OUT / key
        if key not in links and path.is_symlink() and path.parent.resolve().is_relative_to(OUT) and os.readlink(path) == os.path.relpath(ROOT / src, path.parent):
            path.unlink()
    # Replace only shortcuts created by this index when an asset moves.
    for key, src in links.items():
        path = OUT / key
        if not path.parent.resolve().is_relative_to(OUT):
            raise ValueError(path)
        path.parent.mkdir(parents=True, exist_ok=True)
        if path.is_symlink() and path.resolve() == ROOT / src:
            continue
        if path.is_symlink() and key in previous and os.readlink(path) == os.path.relpath(ROOT / previous[key], path.parent):
            path.unlink()
        path.symlink_to(os.path.relpath(ROOT / src, path.parent))
    manifest.write_text(json.dumps(links, ensure_ascii=False, indent=2))
    template = Path(__file__).with_suffix('.html').read_text()
    data = json.dumps(sorted(links.items()), ensure_ascii=False).replace('<', r'\u003c')
    (OUT / 'index.html').write_text(template.replace('/*INDEX*/', data))
    print(f'{len(links)} liên kết: {OUT}')


if __name__ == '__main__':
    main()
