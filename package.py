#!/usr/bin/env python3
"""Package only the companion and documentation, never test/game/mod assemblies."""
import hashlib
from pathlib import Path
import shutil
import zipfile

root = Path(__file__).resolve().parent
out = root / 'dist/NetworkAnarchyTreeCompatibility'
for name in ['README.md', 'LICENSE', 'INVESTIGATION.md', 'VALIDATION.txt', 'WORKSHOP.txt']:
    shutil.copyfile(root / name, out / name)
notices = []
for name, path in [('Network Anarchy', root.parent / 'NetworkAnarchy/LICENSE'), ('Tree Control', root.parent / 'TreeControl-source/LICENSE.txt')]:
    notices.append(name + '\n\n' + path.read_text())
(out / 'THIRD-PARTY-LICENSES.txt').write_text('\n\n'.join(notices) + '\n')
allowed = {'NetworkAnarchyTreeCompatibility.dll', 'README.md', 'LICENSE', 'INVESTIGATION.md', 'VALIDATION.txt', 'THIRD-PARTY-LICENSES.txt', 'WORKSHOP.txt'}
assert {p.name for p in out.iterdir()} == allowed
archive = root / 'dist/NetworkAnarchyTreeCompatibility-1.0.zip'
with zipfile.ZipFile(archive, 'w', zipfile.ZIP_DEFLATED) as z:
    for path in sorted(out.iterdir()):
        z.write(path, 'NetworkAnarchyTreeCompatibility/' + path.name)
with zipfile.ZipFile(archive) as z:
    assert len([n for n in z.namelist() if n.endswith('.dll')]) == 1
    assert z.testzip() is None
print(str(archive))
print('SHA-256: ' + hashlib.sha256(archive.read_bytes()).hexdigest())
