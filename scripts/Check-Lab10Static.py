"""Локальна статична перевірка Lab10 (Python 3, PyYAML). Не замінює kubectl або dotnet."""
from pathlib import Path
import json, re, xml.etree.ElementTree as ET
import yaml
root=Path(__file__).resolve().parents[1]
checks=[]
def check(name, value):
    if not value: raise AssertionError(name)
    checks.append(name)
paths=list((root/'deploy/k8s').rglob('*.yaml'))
objs=[]
for path in paths:
    ds=list(yaml.safe_load_all(path.read_text(encoding='utf-8')))
    check(f'YAML {path.relative_to(root)}',all(isinstance(x,dict) and 'apiVersion' in x and 'kind' in x for x in ds))
    objs.extend(ds)
index={(o['kind'],o['metadata']['name']):o for o in objs}
check('Unique object identity',len(index)==len(objs))
check('No Secret objects committed',not any(o['kind']=='Secret' for o in objs))
check('Namespace isolation',all(o['kind']=='Namespace' or o['metadata'].get('namespace')=='gamestore-lab10' for o in objs))
for (kind,name),o in index.items():
    if kind=='Service':
        deployment=index['Deployment',name]
        pod=deployment['spec']['template']
        check(f'{name}: ClusterIP selector',o['spec']['type']=='ClusterIP' and o['spec']['selector']==pod['metadata']['labels']==deployment['spec']['selector']['matchLabels'])
        ports={p['containerPort'] for c in pod['spec']['containers'] for p in c.get('ports',[])}
        check(f'{name}: Service targetPort',all(p['targetPort'] in ports for p in o['spec']['ports']))
    if kind=='Deployment':
        for c in o['spec']['template']['spec']['containers']:
            for e in c.get('envFrom',[]):
                if 'configMapRef' in e: check(f'{name}: ConfigMap ref',('ConfigMap',e['configMapRef']['name']) in index)
            if 'livenessProbe' in c:
                check(f'{name}: independent probes',c['livenessProbe']['httpGet']=={'path':'/health/live','port':8080} and c['readinessProbe']['httpGet']=={'path':'/health/ready','port':8080})
                check(f'{name}: non-root image',c['securityContext']['runAsNonRoot'] and c['imagePullPolicy']=='IfNotPresent' and c['image'].endswith(':v1'))
        for v in o['spec']['template']['spec'].get('volumes',[]):
            check(f'{name}: PVC ref',('PersistentVolumeClaim',v['persistentVolumeClaim']['claimName']) in index)
for n in ['catalog-api','gateway']:
    check(f'{n}: two replicas',index['Deployment',n]['spec']['replicas']==2)
check('Initializer Job',index['Job','database-init']['spec']['template']['spec']['restartPolicy']=='Never')
for p in root.rglob('*.csproj'):
    t=ET.parse(p)
    for ref in t.findall('.//ProjectReference'):
        target=(p.parent/ref.attrib['Include'].replace('\\','/')).resolve()
        check(f'ProjectReference {p.stem} -> {target.stem}',target.is_file())
for p in list(root.rglob('*.props'))+list(root.rglob('*.slnx')):
    ET.parse(p);check(f'XML {p.relative_to(root)}',True)
for p in root.rglob('*.json'):
    json.loads(p.read_text(encoding='utf-8-sig'));check(f'JSON {p.relative_to(root)}',True)
def refs(p,seen=None):
    seen=set() if seen is None else seen
    if p in seen:return seen
    seen.add(p)
    for ref in ET.parse(p).findall('.//ProjectReference'):refs((p.parent/ref.attrib['Include'].replace('\\','/')).resolve(),seen)
    return seen
for d in root.rglob('Dockerfile'):
    s=d.read_text(); cs=list(d.parent.glob('*.csproj'))
    if not cs or 'AS publish' not in s:continue
    prefix=s.split('RUN dotnet restore')[0]
    check(f'{d.relative_to(root)}: restore graph',all(str(p.relative_to(root)).replace('\\','/') in prefix for p in refs(cs[0].resolve())))
    check(f'{d.relative_to(root)}: stages, runtime, USER',all(x in s for x in ['AS build','AS publish','AS final','aspnet:8.0','USER app','--no-restore']))
common=(root/'Platform.ServiceDefaults/Extensions.cs').read_text()
for endpoint in ['/health/live','/health/ready','/health/startup']:
    check(f'Health endpoint {endpoint}',endpoint in common)
for p in [root/'Platform.ApiGateway/Program.cs',root/'Platform.Aggregator/Program.cs',*root.glob('Services/*/*/Program.cs')]:
    if 'WebApplication.CreateBuilder' in p.read_text():check(f'MapDefaultEndpoints {p.relative_to(root)}','MapDefaultEndpoints()' in p.read_text())
for n in ['orders','catalog','reviews']:
    name={'orders':'Orders.Api','catalog':'Catalog.Api','reviews':'Reviews.WebApi'}[n]
    p=root/'Services'/n.title()/name/'Program.cs'; s=p.read_text()
    check(f'{name}: container/local h2c','ListenAnyIP' in s and 'ListenLocalhost' in s and 'HttpProtocols.Http2' in s)
    cm=index['ConfigMap','aggregator-config']['data'];check(f'{name}: gRPC DNS',cm[f'Lab10__Grpc__{n}']==f'http://{n}-api:8081')
print(f'{len(checks)} static checks passed; {len(paths)} YAML files, {len(objs)} Kubernetes objects')
for c in checks:print('PASS '+c)
