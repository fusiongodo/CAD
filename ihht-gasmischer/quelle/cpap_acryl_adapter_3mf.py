"""CPAP-auf-Acrylschlauch-Adapter (Alex 03.12.): altes ihht-pi-Teil „HPOConnector CPAP-Acryl“, Variante ID 12,4
(Acrylschlauch 12 mm; 12,4 passt laut Sammler-Mix-Acryl-Test am besten), CPAP-Seite 22 mm. Netz unverändert aus
../druck/cpap_acryl_adapter_id12_4.stl (Onshape-Export vom 21.11.), stehend gedruckt wie damals.
<venv>/bin/python cpap_acryl_adapter_3mf.py  ->  ../druck/cpap_acryl_adapter.3mf"""
import os
import trimesh
from ihht.bambu import write_3mf

HERE = os.path.dirname(os.path.abspath(__file__))
m = trimesh.load(os.path.join(HERE, '..', 'druck', 'cpap_acryl_adapter_id12_4.stl'))
assert m.is_watertight
m.apply_translation([-m.bounds.mean(axis=0)[0], -m.bounds.mean(axis=0)[1], -m.bounds[0][2]])
out = os.path.join(HERE, '..', 'druck', 'cpap_acryl_adapter.3mf')
write_3mf([('CPAP auf Acryl 12 (ID 12,4)', m, 128.0, 128.0)], out,
          proc=dict(layer_height='0.2', wall_loops='4', sparse_infill_density='40%', brim_type='no_brim', enable_support='0'))
print('3MF', out, '%.1f x %.1f x %.1f' % tuple(m.extents))
