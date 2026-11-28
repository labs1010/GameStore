"""Structural checks only; not a substitute for dotnet build or MongoDB tests."""
from pathlib import Path
import json, re, xml.etree.ElementTree as ET, zipfile, sys
root=Path(__file__).resolve().parent.parent
reviews=root/'Services/Reviews'
expected={'Domain':set(),'Application':{'Reviews.Domain'},'Infrastructure':{'Reviews.Domain','Reviews.Application'},'WebApi':{'Reviews.Application','Reviews.Infrastructure','Platform.ServiceDefaults','Platform.EventBus','Platform.Security'},'Tests':{'Reviews.WebApi'}}
for layer, dependencies in expected.items():
    file=reviews/f'Reviews.{layer}'/f'Reviews.{layer}.csproj'
    refs=ET.parse(file).findall('.//ProjectReference')
    assert {Path(r.attrib['Include']).stem for r in refs}==dependencies, file
    assert all((file.parent/r.attrib['Include']).is_file() for r in refs), file
    print('PASS references',layer)
solution=ET.parse(root/'Platform.slnx')
projects=solution.findall('.//Project')
assert len(projects)>=16
assert {p.attrib['Path'] for p in projects} == {p.relative_to(root).as_posix() for p in root.rglob('*.csproj')}
assert not ET.parse(root/'Platform.Caching/Platform.Caching.csproj').findall('.//ProjectReference')
for p in projects: assert (root/p.attrib['Path']).is_file(),p.attrib['Path']
for p in root.rglob('*.csproj'): ET.parse(p)
for p in root.rglob('*.json'): json.loads(p.read_text(encoding='utf-8-sig'))
print('PASS solution (all current projects), csproj XML and JSON parse')
for layer in ['Domain','Application']:
    text='\n'.join(p.read_text() for p in (reviews/f'Reviews.{layer}').rglob('*.cs'))
    assert 'IMongoCollection' not in text and 'using MongoDB.Driver' not in text and 'Platform.Caching' not in text
    if layer=='Domain': assert '[Bson' not in text
print('PASS inner layer source boundaries')
# Verify fixture identities and links, not runtime BSON serialization.
fixtures=json.loads((root/'docs/mongodb-examples.json').read_text())
ids={c:{d['_id']['$oid'] for d in docs} for c,docs in fixtures.items()}
for collection,docs in fixtures.items():
    assert len(ids[collection])==len(docs)
    for d in docs:
        if 'gameId' in d: assert int(d['gameId']['$numberLong'])>0
        if 'discussionId' in d: assert d['discussionId']['$oid'] in ids['discussions']
        if collection=='reviews': assert 1<=int(d['rating']['$numberInt'])<=5 and len(d['comments'])<=20
assert len({(d['gameId']['$numberLong'],d['author']['alias']) for d in fixtures['reviews']})==len(fixtures['reviews'])
print('PASS fixture identities, links, ratings and author uniqueness')
index=(reviews/'Reviews.Infrastructure/Seeding/IndexCreationService.cs').read_text()
raw=re.search(r'private const string Schemas = """\s*(.*?)\s*""";',index,re.S).group(1)
schemas=json.loads(raw)
assert set(schemas)==set(fixtures)
for c,s in schemas.items(): assert {'version','updatedAt','author'} <= set(s['required'])
assert schemas['reviews']['properties']['gameId']['bsonType']=='long'
print('PASS embedded schema JSON')
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        original={n.removeprefix('GameStore/'):z.read(n) for n in z.namelist() if not n.endswith('/')}
    changed=[]
    for name,data in original.items():
        p=root/name
        assert p.is_file(),name
        if p.read_bytes()!=data: changed.append(name)
    allowed={'.env.example','Platform.slnx','Platform.AppHost/AppHost.cs','Platform.AppHost/Platform.AppHost.csproj','README.md','db/p3/collections.js','db/p3/seed.js','db/p3/verify.js','scripts/access.js'}
    assert set(changed)<=allowed,changed
    print('PASS all',len(original),'original files retained;',len(changed),'intentional modifications; Orders, Catalog, SQL, fixtures unchanged')
    print('Changed:',', '.join(changed))
