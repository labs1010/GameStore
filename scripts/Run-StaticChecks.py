"""Run source-only structural checks on the current working tree, without deleting local data."""
from pathlib import Path
import shutil, subprocess, sys, tempfile
root = Path(__file__).resolve().parent.parent
checks = ['Check-FinalStatic.py', 'Test-Lab04Static.py', 'Test-Lab05Static.py', 'Test-Lab06Static.py', 'Test-Lab07Static.py', 'Test-Lab08Static.py', 'Test-Lab09Static.py', 'Check-Lab10Static.py']
ignore = shutil.ignore_patterns('.git','.env','.vs','.pulumi','.lab09','.lab10','bin','obj','__pycache__','TestResults','*.bundle','*.zip','*.log','*.pfx','*.pem','*.jwk','keys','logs','Pulumi.*.yaml','aspirate-secrets.json','aspirate-state.json','aspirate-settings.json','aspire-manifest.json','manifest.json','appsettings.Local.json','appsettings.*.local.json')
with tempfile.TemporaryDirectory(prefix='gamestore-static-') as tmp:
    stage=Path(tmp)/'GameStore'
    shutil.copytree(root, stage, ignore=ignore)
    failures=[]
    for name in checks:
        print(f'\n=== {name} ===',flush=True)
        if subprocess.run([sys.executable,str(stage/'scripts'/name)],cwd=stage).returncode: failures.append(name)
    print(f'\nStatic check scripts: {len(checks)-len(failures)}/{len(checks)} successful; not a build or runtime test.')
    if failures: print('Failed:',', '.join(failures));sys.exit(1)
