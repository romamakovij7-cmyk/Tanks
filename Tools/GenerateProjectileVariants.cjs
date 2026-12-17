// Generates the rapid and heavy projectile prefabs from Projectile.prefab.
const fs = require('fs');
const crypto = require('crypto');
const read = p => fs.readFileSync(p, 'utf8');
const write = (p, text) => fs.writeFileSync(p, text.replace(/\r\n/g, '\n').replace(/[ \t]+$/gm, ''));
function guidFor(file, importer) {
  const meta = file + '.meta';
  if (fs.existsSync(meta)) return read(meta).match(/^guid: (\w+)/m)[1];
  const guid = crypto.randomBytes(16).toString('hex');
  write(meta, 'fileFormatVersion: 2\nguid: ' + guid + '\n' + importer);
  return guid;
}
const matImporter = 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n';
const prefabImporter = 'PrefabImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n';
const matDir = 'Assets/Art/Materials/Targets/';
const matGuid = name => read(matDir + 'M_Target' + name + '.mat.meta').match(/^guid: (\w+)/m)[1];
const blueFile = matDir + 'M_ProjectileBlue.mat';
const blue = read(matDir + 'M_TargetHealth.mat')
  .replace(/m_Name: M_TargetHealth/, 'm_Name: M_ProjectileBlue')
  .replace(/(- _BaseColor: )[^\n\r]+/, '$1{r: 0.06, g: 0.55, b: 1, a: 1}')
  .replace(/(- _Color: )[^\n\r]+/, '$1{r: 0.06, g: 0.55, b: 1, a: 1}');
write(blueFile, blue);
const blueGuid = guidFor(blueFile, matImporter);
const source = read('Assets/Prefabs/Projectiles/Projectile.prefab');
const renderer = source.match(/^--- !u!23 &\d+\r?\nMeshRenderer:[\s\S]*?(?=^--- !u!)/m)[0];
const common = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n';
function band(index, z, material) {
  const go = 100001 + index, tr = 400001 + index, mesh = 3300001 + index, render = 2300001 + index;
  const q = 0.7071068;
  return {
    tr,
    yaml: '--- !u!1 &' + go + '\nGameObject:\n' + common +
      '  serializedVersion: 6\n  m_Component:\n  - component: {fileID: ' + tr + '}\n  - component: {fileID: ' + mesh + '}\n  - component: {fileID: ' + render + '}\n' +
      '  m_Layer: 0\n  m_Name: Band\n  m_TagString: Untagged\n  m_Icon: {fileID: 0}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n' +
      '--- !u!4 &' + tr + '\nTransform:\n' + common + '  m_GameObject: {fileID: ' + go + '}\n  serializedVersion: 2\n' +
      '  m_LocalRotation: {x: ' + q + ', y: 0, z: 0, w: ' + q + '}\n  m_LocalPosition: {x: 0, y: 0, z: ' + z + '}\n' +
      '  m_LocalScale: {x: 1.04, y: 0.045, z: 1.04}\n  m_Children: []\n  m_Father: {fileID: 400000}\n  m_LocalEulerAnglesHint: {x: 90, y: 0, z: 0}\n' +
      '--- !u!33 &' + mesh + '\nMeshFilter:\n' + common + '  m_GameObject: {fileID: ' + go + '}\n' +
      '  m_Mesh: {fileID: 10206, guid: 0000000000000000e000000000000000, type: 0}\n' +
      renderer.replace(/^--- !u!23 &\d+/, '--- !u!23 &' + render)
        .replace(/m_GameObject: \{fileID: \d+\}/, 'm_GameObject: {fileID: ' + go + '}')
        .replace(/(m_Materials:\s*- \{fileID: 2100000, guid: )\w+/, '$1' + material)
  };
}
for (const [name, color, offsets, bandMaterial] of [
  ['RapidProjectile', blueGuid, [0], matGuid('Cream')],
  ['HeavyProjectile', matGuid('Red'), [-0.2, 0.2], matGuid('Steel')]
]) {
  const bands = offsets.map((z, i) => band(i, z, bandMaterial));
  const yaml = source.replace('m_Name: Projectile', 'm_Name: ' + name)
    .replace('m_Children: []', 'm_Children:\n' + bands.map(b => '  - {fileID: ' + b.tr + '}').join('\n'))
    .replace(/(m_Materials:\s*- \{fileID: 2100000, guid: )\w+/, '$1' + color);
  const file = 'Assets/Prefabs/Projectiles/' + name + '.prefab';
  write(file, yaml + '\n' + bands.map(b => b.yaml).join('\n'));
  console.log(name + ': ' + guidFor(file, prefabImporter));
}
