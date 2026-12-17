// Regenerates Target.prefab and its materials. Run from the Unity project root.
const fs = require('fs');
const crypto = require('crypto');
const path = require('path');
const guid = () => crypto.randomBytes(16).toString('hex');
const read = p => fs.readFileSync(p, 'utf8');
const write = (p, s) => fs.writeFileSync(p, s.replace(/\r\n/g, '\n').replace(/[ \t]+$/gm, ''));
function assetGuid(p, meta) {
  const file = p + '.meta';
  if (fs.existsSync(file)) return read(file).match(/^guid: ([a-f0-9]+)/m)[1];
  const id = guid();
  write(file, 'fileFormatVersion: 2\nguid: ' + id + '\n' + meta);
  return id;
}
const folder = 'Assets/Art/Materials/Targets';
fs.mkdirSync(folder, { recursive: true });
assetGuid(folder, 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
const template = read('Assets/Art/Materials/M_TankAccent.mat');
const palettes = {
  Housing: [0.12, 0.17, 0.16, 0.65],
  Steel: [0.36, 0.42, 0.39, 0.78],
  Orange: [0.95, 0.36, 0.055, 0.18],
  Cream: [0.87, 0.81, 0.62, 0.12],
  Red: [0.69, 0.085, 0.045, 0.25],
  Black: [0.035, 0.045, 0.045, 0.15],
  Health: [0.12, 0.9, 0.4, 0.05],
};
const materials = {};
for (const [name, [r,g,b,metal]] of Object.entries(palettes)) {
  const file = folder + '/M_Target' + name + '.mat';
  const color = '{r: ' + r + ', g: ' + g + ', b: ' + b + ', a: 1}';
  const mat = template.replace(/m_Name: M_TankAccent/, 'm_Name: M_Target' + name)
    .replace(/(- _BaseColor: )[^\n\r]+/, '$1' + color)
    .replace(/(- _Color: )[^\n\r]+/, '$1' + color)
    .replace(/(- _Metallic: )[^\n\r]+/, '$1' + metal);
  write(file, mat);
  materials[name] = assetGuid(file, 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
}
const scriptGuid = read('Assets/Scripts/Combat/DamageableTarget.cs.meta').match(/^guid: (\w+)/m)[1];
const displayGuid = assetGuid('Assets/Scripts/Combat/TargetHealthDisplay.cs',
  'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
const source = read('Assets/Prefabs/Projectiles/Projectile.prefab');
const rendererTemplate = source.match(/^--- !u!23 &\d+\r?\nMeshRenderer:[\s\S]*?(?=^--- !u!)/m)[0];
const vec = a => '{x: ' + a[0] + ', y: ' + a[1] + ', z: ' + a[2] + '}';
const quat = a => '{x: ' + a[0] + ', y: ' + a[1] + ', z: ' + a[2] + ', w: ' + a[3] + '}';
const identity = [0,0,0,1];
const axisAngle = (axis, deg) => {
  const s = Math.sin(deg * Math.PI / 360);
  return [...axis.map(x => +(x*s).toFixed(7)), +Math.cos(deg*Math.PI/360).toFixed(7)];
};
let next = 200000;
const nodes = [];
function node(name, parent, pos, scale, rotation = identity, mesh = null, mat = null) {
  const n = {name, parent, pos, scale, rotation, mesh, mat, go: ++next, tr: ++next};
  if (mesh) { n.mf = ++next; n.mr = ++next; }
  nodes.push(n);
  return n;
}
const root = {tr: 400000, children: []};
const box = (name, parent, pos, scale, mat, rot = identity) =>
  node(name, parent, pos, scale, rot, 10202, mat);
const disk = (name, pos, diameter, thickness, mat) =>
  node(name, root, pos, [diameter, thickness/2, diameter], axisAngle([1,0,0],90), 10206, mat);

// Plinth, mounting hardware and two braced uprights.
box('Base plate', root, [0,-0.45,0], [1,0.10,0.55], 'Housing');
box('Base lip', root, [0,-0.39,0], [0.92,0.035,0.49], 'Steel');
for (const x of [-0.36,0.36]) {
  box('Foot', root, [x,-0.37,0], [0.18,0.065,0.48], 'Black');
  box('Upright', root, [x*0.7,-0.12,0.055], [0.09,0.54,0.12], 'Steel');
  box('Post collar', root, [x*0.7,-0.30,0.055], [0.14,0.08,0.16], 'Housing');
}
box('Armour backing', root, [0,0.39,0.035], [0.91,0.87,0.19], 'Housing');
box('Face plate', root, [0,0.40,-0.075], [0.82,0.78,0.045], 'Steel');
box('Inset face', root, [0,0.40,-0.103], [0.76,0.72,0.025], 'Housing');
// Stepped circular scoring rings, facing the starting position.
for (const [d,z,m] of [
  [0.69,-0.132,'Black'], [0.65,-0.148,'Cream'],
  [0.55,-0.161,'Red'], [0.45,-0.174,'Cream'],
  [0.35,-0.187,'Red'], [0.24,-0.200,'Cream'],
  [0.13,-0.213,'Orange'], [0.065,-0.225,'Red']
]) disk('Scoring ring', [0,0.40,z], d, 0.018, m);
for (const x of [-0.365,0.365]) for (const y of [0.055,0.745]) {
  disk('Corner bolt', [x,y,-0.13], 0.055, 0.027, 'Black');
  box('Bolt slot', root, [x,y,-0.148], [0.033,0.009,0.009], 'Steel', axisAngle([0,0,1],45));
}
for (const x of [-0.455,0.455]) {
  box('Edge rail', root, [x,0.39,-0.015], [0.045,0.83,0.20], 'Black');
  for (const y of [0.20,0.32,0.44,0.56])
    box('Rail vent', root, [x,y,-0.12], [0.029,0.042,0.018], 'Orange');
}
box('Warning strip', root, [0,-0.32,-0.20], [0.67,0.08,0.035], 'Black');
for (let i=0;i<7;i++)
  box('Warning stripe', root, [-0.27+i*0.09,-0.32,-0.222],
    [0.045,0.064,0.012], 'Orange', axisAngle([0,0,1],-25));
box('Rear brace', root, [0,0.30,0.16], [0.58,0.10,0.09], 'Steel');
for (const x of [-0.3,0.3])
  box('Rear rib', root, [x,0.42,0.16], [0.055,0.64,0.075], 'Steel');

const billboard = node('Health display', root, [0,1.08,0], [1,1,1]);
box('Health frame', billboard, [0,0,0], [0.96,0.16,0.025], 'Steel');
box('Health background', billboard, [0,0,-0.017], [0.90,0.12,0.018], 'Black');
const fill = box('Health fill', billboard, [0,0,-0.032], [0.82,0.074,0.014], 'Health');
for (let i=1;i<10;i++)
  box('Health division', billboard, [-0.41+i*0.082,0,-0.043], [0.008,0.078,0.008], 'Black');

const head = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n';
const common = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n';
function go(id, name, components) {
  return '--- !u!1 &' + id + '\nGameObject:\n' + common +
    '  serializedVersion: 6\n  m_Component:\n' +
    components.map(c => '  - component: {fileID: ' + c + '}\n').join('') +
    '  m_Layer: 0\n  m_Name: ' + name + '\n  m_TagString: Untagged\n  m_Icon: {fileID: 0}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n';
}
function transform(id, goId, parent, pos, scale, rot, children) {
  return '--- !u!4 &' + id + '\nTransform:\n' + common +
    '  m_GameObject: {fileID: ' + goId + '}\n  serializedVersion: 2\n' +
    '  m_LocalRotation: ' + quat(rot) + '\n  m_LocalPosition: ' + vec(pos) +
    '\n  m_LocalScale: ' + vec(scale) + '\n  m_ConstrainProportionsScale: 0\n' +
    (children.length ? '  m_Children:\n' + children.map(c=>'  - {fileID: '+c.tr+'}\n').join('') : '  m_Children: []\n') +
    '  m_Father: {fileID: ' + parent + '}\n  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}\n';
}
function mono(id, goId, script, fields) {
  return '--- !u!114 &' + id + '\nMonoBehaviour:\n' + common +
    '  m_GameObject: {fileID: ' + goId + '}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n' +
    '  m_Script: {fileID: 11500000, guid: ' + script + ', type: 3}\n  m_Name: \n  m_EditorClassIdentifier: \n' + fields;
}
let yaml = head + go(100000,'Target',[400000,6500000,11400000,11400001]) +
  transform(400000,100000,0,[0,0,0],[1.6,1.6,1.6],identity,nodes.filter(n=>n.parent===root)) +
  '--- !u!65 &6500000\nBoxCollider:\n' + common +
  '  m_GameObject: {fileID: 100000}\n  m_Material: {fileID: 0}\n' +
  '  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n' +
  '  m_ExcludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n' +
  '  m_LayerOverridePriority: 0\n  m_IsTrigger: 0\n  m_ProvidesContacts: 0\n  m_Enabled: 1\n' +
  '  serializedVersion: 3\n  m_Size: {x: 0.91, y: 1.3, z: 0.46}\n  m_Center: {x: 0, y: 0.15, z: -0.02}\n' +
  mono(11400000,100000,scriptGuid,'  maxHealth: 100\n') +
  mono(11400001,100000,displayGuid,'  billboard: {fileID: '+billboard.tr+'}\n  fill: {fileID: '+fill.tr+'}\n  fillRenderer: {fileID: '+fill.mr+'}\n  fullWidth: 0.82\n  damageRenderers:\n' +
    nodes.filter(n=>['Face plate','Inset face','Scoring ring'].includes(n.name))
      .map(n=>'  - {fileID: '+n.mr+'}\n').join(''));
for (const n of nodes) {
  yaml += go(n.go,n.name,n.mesh ? [n.tr,n.mf,n.mr] : [n.tr]);
  yaml += transform(n.tr,n.go,n.parent.tr,n.pos,n.scale,n.rotation,nodes.filter(c=>c.parent===n));
  if (!n.mesh) continue;
  yaml += '--- !u!33 &' + n.mf + '\nMeshFilter:\n' + common +
    '  m_GameObject: {fileID: ' + n.go + '}\n  m_Mesh: {fileID: ' + n.mesh +
    ', guid: 0000000000000000e000000000000000, type: 0}\n';
  yaml += rendererTemplate.replace(/^--- !u!23 &\d+/, '--- !u!23 &' + n.mr)
    .replace(/m_GameObject: \{fileID: \d+\}/, 'm_GameObject: {fileID: '+n.go+'}')
    .replace(/(m_Materials:\s*- \{fileID: 2100000, guid: )\w+/, '$1'+materials[n.mat])
    .replace(/\r?\n$/, '') + '\n';
}
const prefab = 'Assets/Prefabs/Targets/Target.prefab';
write(prefab, yaml);
assetGuid(prefab, 'PrefabImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
console.log('Generated target with ' + nodes.length + ' parts.');
