# Writes a self-contained HTML viewer for a model: the GLB embedded as base64, three.js from the CDN, orbit to turn
# and zoom. Opens by double-click (file://), no server, so a model can be looked at without Unity.
#
#   From a Blender script:  import viewer; viewer.export(bpy, "previews/DogShip.html", "DogShip")
#   Standalone:             python viewer.py <model.glb> <out.html> [title]

import base64
import os
import sys
import tempfile

PAGE = """<!DOCTYPE html>
<html><head><meta charset="utf-8"><title>{title}</title>
<style>html,body{{margin:0;height:100%;background:#2b3440;overflow:hidden;font:14px sans-serif;color:#dde}}
#info{{position:absolute;left:10px;top:8px}}</style>
<script type="importmap">{{ "imports": {{
  "three": "https://unpkg.com/three@0.160.0/build/three.module.js",
  "three/addons/": "https://unpkg.com/three@0.160.0/examples/jsm/" }} }}</script></head>
<body><div id="info">{title} - drag to turn, wheel to zoom, right-drag to pan</div>
<script type="module">
import * as THREE from 'three';
import {{ OrbitControls }} from 'three/addons/controls/OrbitControls.js';
import {{ GLTFLoader }} from 'three/addons/loaders/GLTFLoader.js';
const data = Uint8Array.from(atob('{glb}'), c => c.charCodeAt(0)).buffer;
const renderer = new THREE.WebGLRenderer({{ antialias: true }});
renderer.setPixelRatio(devicePixelRatio);
renderer.shadowMap.enabled = true;
document.body.appendChild(renderer.domElement);
const scene = new THREE.Scene();
scene.background = new THREE.Color(0x2b3440);
const camera = new THREE.PerspectiveCamera(35, 1, 0.01, 1000);
const controls = new OrbitControls(camera, renderer.domElement);
scene.add(new THREE.HemisphereLight(0xdde8ff, 0x554433, 1.2));
const sun = new THREE.DirectionalLight(0xffffff, 2.2);
sun.castShadow = true;
sun.shadow.mapSize.set(2048, 2048);
scene.add(sun);
new GLTFLoader().parse(data, '', gltf => {{
  const model = gltf.scene;
  model.traverse(o => {{ if (o.isMesh) {{ o.castShadow = o.receiveShadow = true; }} }});
  scene.add(model);
  const box = new THREE.Box3().setFromObject(model);
  const size = box.getSize(new THREE.Vector3()).length();
  const center = box.getCenter(new THREE.Vector3());
  const ground = new THREE.Mesh(new THREE.CircleGeometry(size, 64), new THREE.MeshStandardMaterial({{ color: 0x3d4a58 }}));
  ground.rotation.x = -Math.PI / 2;
  ground.position.y = box.min.y;
  ground.receiveShadow = true;
  scene.add(ground);
  sun.position.copy(center).add(new THREE.Vector3(size, size * 1.5, size * 0.7));
  sun.target.position.copy(center);
  scene.add(sun.target);
  const cam = sun.shadow.camera;
  cam.left = cam.bottom = -size; cam.right = cam.top = size; cam.far = size * 5;
  controls.target.copy(center);
  camera.position.copy(center).add(new THREE.Vector3(size * 0.8, size * 0.6, size * 0.9));
  camera.near = size / 200; camera.far = size * 20; camera.updateProjectionMatrix();
}});
function resize() {{
  renderer.setSize(innerWidth, innerHeight);
  camera.aspect = innerWidth / innerHeight;
  camera.updateProjectionMatrix();
}}
addEventListener('resize', resize);
resize();
renderer.setAnimationLoop(() => {{ controls.update(); renderer.render(scene, camera); }});
</script></body></html>
"""


def write(glb_path, html_path, title):
    with open(glb_path, "rb") as f:
        glb = base64.b64encode(f.read()).decode("ascii")
    os.makedirs(os.path.dirname(os.path.abspath(html_path)), exist_ok=True)
    with open(html_path, "w", encoding="utf-8") as f:
        f.write(PAGE.format(title=title, glb=glb))


def export(bpy, html_path, title):
    """Exports the open Blender scene as GLB (vertex colours kept) and writes its viewer."""
    glb = os.path.join(tempfile.gettempdir(), title + ".glb")
    bpy.ops.export_scene.gltf(filepath=glb, export_format='GLB', export_apply=True, export_vertex_color='ACTIVE')
    write(glb, html_path, title)
    os.remove(glb)


if __name__ == "__main__":
    write(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else os.path.splitext(os.path.basename(sys.argv[1]))[0])
