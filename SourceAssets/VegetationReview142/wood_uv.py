"""Preserve authored branch coordinates in the runtime's primary UV channel."""
from array import array
import hashlib,math

def promote_branch_uv(mesh):
 source=mesh.uv_layers.get('UV_map_01')
 if source is None:raise RuntimeError('Authored branch UV_map_01 is missing: '+mesh.name)
 values=array('f',[0.0])*(len(mesh.loops)*2);source.data.foreach_get('uv',values)
 if not values or not all(math.isfinite(v) for v in values):raise RuntimeError('Invalid branch UV coordinates')
 lo=[min(values[i::2]) for i in range(2)];hi=[max(values[i::2]) for i in range(2)]
 if any(hi[i]-lo[i]<=.1 for i in range(2)):raise RuntimeError('Authored branch UV channel is degenerate')
 primary=mesh.uv_layers.get('UVMap')
 if primary is None:primary=mesh.uv_layers.new(name='UVMap')
 if mesh.uv_layers[0]!=primary:raise RuntimeError('UVMap must be the first FBX UV channel')
 before=array('f',[0.0])*len(values);primary.data.foreach_get('uv',before)
 primary.data.foreach_set('uv',values);mesh.uv_layers.active_index=0;primary.active_render=True
 copied=array('f',[0.0])*len(values);primary.data.foreach_get('uv',copied)
 assert copied.tobytes()==values.tobytes()
 mesh.calc_tangents(uvmap='UVMap')
 return {'source_channel':'UV_map_01','destination_channel':'UVMap (FBX/Unity UV0)',
 'loops':len(mesh.loops),'old_uv0_min':[min(before[i::2]) for i in range(2)],'old_uv0_max':[max(before[i::2]) for i in range(2)],
 'uv0_min':lo,'uv0_max':hi,'copied_bit_exact':True,'uv_values_sha256':hashlib.sha256(copied.tobytes()).hexdigest(),
 'original_named_channel_retained':True,'tangents_recalculated_from_uv0':True}
