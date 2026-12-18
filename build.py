#!/usr/bin/env python3
"""Build only into this workspace; never deploy to the game or Workshop."""
import hashlib
import json
import os
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parent
workspace = root.parent
steam = Path(os.environ.get('STEAM_APPS', str(Path.home() / 'Library/Application Support/Steam/steamapps')))
managed = steam / 'common/Cities_Skylines/Cities.app/Contents/Resources/Data/Managed'
workshop = steam / 'workshop/content/255710'
dotnet = Path(os.environ.get('DOTNET', str(workspace / '.tools/dotnet/dotnet')))
sdk = sorted((dotnet.parent / 'sdk').glob('*/Roslyn/bincore/csc.dll'))[-1]
out = root / 'dist/NetworkAnarchyTreeCompatibility'
out.mkdir(parents=True, exist_ok=True)
references = [managed / n for n in ['mscorlib.dll', 'System.dll', 'System.Core.dll', 'Assembly-CSharp.dll', 'ColossalManaged.dll', 'UnityEngine.dll', 'ICities.dll']]
references += [workshop / '2040656402/CitiesHarmony.Harmony.dll', workshop / '2862881785/CitiesHarmony.API.dll']
audited = references + [workshop / p for p in ['2862881785/NetworkAnarchy.dll', '2960858317/TreeControl.dll', '2956854293/PropControl.dll', '2996538702/BuildingControl.dll', '1619685021/MoveIt.dll']]
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
before = {str(p): digest(p) for p in audited}
cmd = [str(dotnet), str(sdk), '/nologo', '/target:library', '/nostdlib+', '/optimize+', '/platform:anycpu', '/langversion:5', '/deterministic+', '/out:' + str(out / 'NetworkAnarchyTreeCompatibility.dll')]
cmd += ['/reference:' + str(p) for p in references]
cmd += [str(p) for p in sorted((root / 'src').glob('*.cs'))]
subprocess.run(cmd, check=True)
assert before == {str(p): digest(p) for p in audited}, 'Input assembly changed during build'
report = {'compiler': str(sdk.relative_to(workspace)), 'target': 'AnyCPU / game .NET 3.5 references', 'source_sha256': {str(p.relative_to(root)): digest(p) for p in sorted((root / 'src').glob('*.cs'))}, 'input_sha256': before, 'output_sha256': digest(out / 'NetworkAnarchyTreeCompatibility.dll')}
(root / 'build-report.json').write_text(json.dumps(report, indent=2) + '\n')
print(json.dumps({'dll': str(out / 'NetworkAnarchyTreeCompatibility.dll'), 'sha256': report['output_sha256']}, indent=2))
