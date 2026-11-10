"""Inspect and reduce the acquired Chassepot rifle without replacing authored UVs/materials.
Run Blender --background --threads 2 --python-exit-code 1 --python this_file --
  --source original/source/'Musket 01.fbx' --output LOD --audit-only
Omit --audit-only to build the 1.31 m, <=4000-triangle two-part LOD and seven anchors.
Add --render for matched source/LOD comparison images.
Uses the existing unskinned boundary-aware collapse helper from build_french_lod141.py.
No Unity, character binding, source asset mutation, or copied source archive.
"""
import argparse
import hashlib
import json
import importlib.util
import statistics
import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector, Matrix


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def write_json(path, value):
    Path(path).write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n')


def mesh_objects():
    return sorted((o for o in bpy.context.scene.objects if o.type=='MESH'),key=lambda o:o.name)


def tri_count(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def coordinate_bounds(points):
    return {'min':[min(p[i] for p in points) for i in range(3)],'max':[max(p[i] for p in points) for i in range(3)]}


def component_data(obj):
    mesh=obj.data
    parent=list(range(len(mesh.vertices)))
    def find(i):
        while parent[i]!=i:
            parent[i]=parent[parent[i]];i=parent[i]
        return i
    for edge in mesh.edges:
        a,b=map(find,edge.vertices)
        if a!=b:parent[a]=b
    groups={}
    for v in mesh.vertices:groups.setdefault(find(v.index),[]).append(v.index)
    mesh.calc_loop_triangles();triangles={};materials={}
    for tri in mesh.loop_triangles:
        g=find(tri.vertices[0]);triangles[g]=triangles.get(g,0)+1
        mi=tri.material_index;materials.setdefault(g,{})[str(mi)]=materials.setdefault(g,{}).get(str(mi),0)+1
    result=[]
    for idx,(root,ids) in enumerate(sorted(groups.items(),key=lambda x:min(x[1]))):
        pts=[obj.matrix_world@mesh.vertices[i].co for i in ids]
        bounds=coordinate_bounds(pts)
        result.append({'index':idx,'min_vertex_index':min(ids),'vertices':len(ids),'triangles':triangles.get(root,0),'bounds':bounds,'center':[(a+b)*.5 for a,b in zip(bounds['min'],bounds['max'])],'material_triangle_counts':materials.get(root,{})})
    return result


def inspect():
    parts=[];allpoints=[]
    for obj in mesh_objects():
        pts=[obj.matrix_world@v.co for v in obj.data.vertices];allpoints.extend(pts)
        uv=obj.data.uv_layers.active
        parts.append({'name':obj.name,'vertices':len(obj.data.vertices),'triangles':tri_count(obj),'bounds':coordinate_bounds(pts),'matrix_world':[list(r) for r in obj.matrix_world],'materials':[m.name if m else None for m in obj.data.materials],'uv_layers':[u.name for u in obj.data.uv_layers],'uv_finite':bool(uv) and all(math.isfinite(c) for x in uv.data for c in x.uv),'vertex_groups':[g.name for g in obj.vertex_groups],'components':component_data(obj)})
    b=coordinate_bounds(allpoints);dims=[hi-lo for lo,hi in zip(b['min'],b['max'])]
    return {'triangles':sum(x['triangles'] for x in parts),'vertices':sum(x['vertices'] for x in parts),'mesh_count':len(parts),'parts':parts,'bounds':b,'world_dimensions':dims,'long_axis':'XYZ'[max(range(3),key=lambda i:dims[i])],'scene_unit_scale':bpy.context.scene.unit_settings.scale_length,'armature_count':sum(o.type=='ARMATURE' for o in bpy.context.scene.objects),'materials':[{'name':m.name,'images':[{'node':n.name,'image':n.image.name,'filepath':n.image.filepath} for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]} for m in bpy.data.materials if m.use_nodes],'images':[{'name':i.name,'size':list(i.size),'filepath':i.filepath,'packed_bytes':len(i.packed_file.data) if i.packed_file else 0,'packed_sha256':hashlib.sha256(bytes(i.packed_file.data)).hexdigest() if i.packed_file else None} for i in bpy.data.images if i.type=='IMAGE']}


def import_source(source):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.import_scene.fbx(filepath=str(source),use_image_search=True)
    bpy.context.scene.render.threads_mode='FIXED';bpy.context.scene.render.threads=2


def stage(report):
    scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=24;scene.cycles.use_denoising=True
    scene.render.threads_mode='FIXED';scene.render.threads=2
    scene.render.resolution_x=1400;scene.render.resolution_y=460;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG'
    scene.view_settings.view_transform='AgX'
    dims=report['world_dimensions'];axes=sorted(range(3),key=lambda i:dims[i],reverse=True)
    right=Vector(tuple(int(i==axes[0]) for i in range(3)));up=Vector(tuple(int(i==axes[1]) for i in range(3)));back=right.cross(up)
    lo,hi=Vector(report['bounds']['min']),Vector(report['bounds']['max']);center=(lo+hi)*.5;length=max(dims)
    scene.world=bpy.data.worlds.new('Neutral rifle audit');scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.17,.19,.22,1);scene.world.node_tree.nodes['Background'].inputs[1].default_value=.65
    for name,direction,energy,size in [('Key',back*2+up*3-right,500,2),('Fill',back*2+up-right*3,300,3),('Rim',-back*2+up*3+right,600,2)]:
        light=bpy.data.lights.new(name,'AREA');light.energy=energy*(length/1.3)**2;light.size=size*length
        obj=bpy.data.objects.new(name,light);scene.collection.objects.link(obj);obj.location=center+direction*length;obj.rotation_euler=(center-obj.location).to_track_quat('-Z','Y').to_euler()
    cam=bpy.data.objects.new('Rifle comparison camera',bpy.data.cameras.new('Rifle comparison camera'));scene.collection.objects.link(cam);scene.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=length*1.12
    return scene,cam,center,right,up,back,length


def render_views(output,report,prefix,views=None):
    scene,cam,center,right,up,back,length=stage(report)
    records={}
    choices=[('side',back),('opposite',-back),('threequarter',back+up*.55+right*.18)]
    for name,direction in choices:
        if views is not None and name not in views:continue
        z=direction.normalized();x=(right-right.dot(z)*z).normalized();y=z.cross(x)
        cam.location=center+direction*length*2
        cam.rotation_euler=Matrix(((x.x,y.x,z.x),(x.y,y.y,z.y),(x.z,y.z,z.z))).to_euler()
        scene.render.filepath=str(output/(prefix+'_'+name+'.png'));bpy.ops.render.render(write_still=True)
        records[name]={'location':list(cam.location),'rotation_euler':list(cam.rotation_euler),'ortho_scale':cam.data.ortho_scale,'target':list(center)}
        print('RIFLE142_RENDER_READY',scene.render.filepath,flush=True)
    return records



COMPONENT_NAMES={0:'Stock_Barrel_Main',1:'Bolt_Shaft',2:'Receiver_Collar',3:'Receiver_Sideplate',4:'Bolt_Handle',5:'Trigger_Guard',6:'Trigger',7:'Fore_Band',8:'Muzzle_Band',9:'Rear_Sight'}
COMPONENT_BUDGETS={0:1900,1:400,2:180,3:100,4:420,5:240,6:112,7:180,8:180,9:240}
SCALE_SOURCE='https://musee-armee.fr/fileadmin/user_upload/Documents/Support-Visite-Fiches-Objets/Fiches-1815-1870/MA_fiche-chassepot.pdf'


def clear_stage():
    for obj in list(bpy.context.scene.objects):
        if obj.type in {'LIGHT','CAMERA'}:bpy.data.objects.remove(obj,do_unlink=True)


def raw_anchors(report):
    obj=mesh_objects()[0];mesh=obj.data;world=obj.matrix_world
    pts=[world@v.co for v in mesh.vertices]
    wood_ids={i for face in mesh.polygons if face.material_index==1 for i in face.vertices}
    wood=[pts[i] for i in wood_ids]
    def wood_section(x,half_width=.001):
        selected=[p for p in wood if abs(p.x-x)<=half_width]
        if not selected:raise RuntimeError('Empty stock section')
        b=coordinate_bounds(selected)
        return Vector((x,(b['min'][1]+b['max'][1])*.5,(b['min'][2]+b['max'][2])*.5)),b
    grip,grip_bounds=wood_section(-.0172)
    fore,fore_bounds=wood_section(.0085,.0015)
    fore.z=fore_bounds['min'][2]
    rear=[p for p in wood if p.x<=report['bounds']['min'][0]+.0007]
    butt_bounds=coordinate_bounds(rear)
    butt=Vector(tuple((a+b)*.5 for a,b in zip(butt_bounds['min'],butt_bounds['max'])))
    nose=[p for p in pts if p.x>=report['bounds']['max'][0]-.00002]
    muzzle_bounds=coordinate_bounds(nose)
    muzzle=Vector((report['bounds']['max'][0],(muzzle_bounds['min'][1]+muzzle_bounds['max'][1])*.5,(muzzle_bounds['min'][2]+muzzle_bounds['max'][2])*.5))
    comps={c['index']:c for c in report['parts'][0]['components']}
    handle=comps[4];collar=comps[2]
    axis=Vector((handle['center'][0],collar['center'][1],collar['center'][2]))
    knob=Vector((handle['center'][0],handle['bounds']['min'][1]+(handle['bounds']['max'][0]-handle['bounds']['min'][0])*.5,handle['center'][2]))
    return {'Grip':list(grip),'Muzzle':list(muzzle),'Butt':list(butt),'ForeEnd':list(fore),'BoltAxis':list(axis),'BoltHandle':list(knob),'UpReference':list(grip+Vector((0,0,.01)))}, {'Trigger':comps[6]['center'],'grip_wood_section_bounds':grip_bounds,'foreend_wood_section_bounds':fore_bounds,'muzzle_section_bounds':muzzle_bounds,'butt_contact_bounds':butt_bounds}


def build_lod(source,output,raw,target_length=1.31,render=False):
    # Reuse the already validated unskinned boundary-aware collapse implementation.
    # Disable bytecode so this tool writes only its owned script/output locations.
    sys.dont_write_bytecode=True
    helper_path=Path(__file__).with_name('build_french_lod141.py')
    spec=importlib.util.spec_from_file_location('unskinned_lod_helper142',helper_path)
    helper=importlib.util.module_from_spec(spec);spec.loader.exec_module(helper)
    if raw['mesh_count']!=1 or len(raw['parts'][0]['components'])!=10 or raw['triangles']!=26318:
        raise RuntimeError('Unexpected original component identity')
    anchors,anchor_details=raw_anchors(raw)
    factor=target_length/raw['world_dimensions'][0]
    report={'source':raw['source'],'source_triangles':raw['triangles'],'raw_world_dimensions':raw['world_dimensions'],'raw_world_bounds':raw['bounds'],'target_length_m':target_length,'uniform_scale':factor,'scale_reference':{'url':SCALE_SOURCE,'page':1,'rifle_without_bayonet_length_m':1.31},'authored_axis':{'forward':'+X','up':'+Z','bolt_handle_side':'-Y'},'raw_blender_world_anchors':anchors,'raw_anchor_details':anchor_details,'scaled_blender_world_anchors':{n:[x*factor for x in v] for n,v in anchors.items()},'anchor_method':'Geometry-derived reference points: stock wrist section, fore-end underside, butt contact face and muzzle opening. Bolt axis follows receiver collar center; handle marker follows original knob center. Hand contact references may be adjusted by character IK without editing rifle geometry.','bolt_source_component_indices':[1,4],'body_source_component_indices':[0,2,3,5,6,7,8,9],'component_names':COMPONENT_NAMES,'component_budgets':COMPONENT_BUDGETS,'helper_script_sha256':sha(helper_path),'original_images':raw['images'],'parts':[]}
    original=mesh_objects()[0]
    bpy.ops.object.select_all(action='DESELECT');original.select_set(True);bpy.context.view_layer.objects.active=original
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
    source_components=raw['parts'][0]['components'];remaining=set(range(10));pieces={}
    for obj in mesh_objects():
        bb=coordinate_bounds([obj.matrix_world@v.co for v in obj.data.vertices])
        idx=min(remaining,key=lambda i:sum(abs(bb[k][a]-source_components[i]['bounds'][k][a]) for k in ['min','max'] for a in range(3)))
        error=sum(abs(bb[k][a]-source_components[idx]['bounds'][k][a]) for k in ['min','max'] for a in range(3))
        if error>1e-6:raise RuntimeError('Source component mapping changed')
        remaining.remove(idx);pieces[idx]=obj;obj.name='SourceComponent_%02d_%s'%(idx,COMPONENT_NAMES[idx])
        obj.data.transform(Matrix.Scale(factor,4)@obj.matrix_world);obj.matrix_world=Matrix.Identity(4);obj.data.update()
    bpy.context.view_layer.update()
    normalized_source=inspect();report['normalized_source_bounds']=normalized_source['bounds']
    if render:report['comparison_cameras']=render_views(output,normalized_source,'source_normalized',{'side','threequarter'});clear_stage()
    for idx,obj in sorted(pieces.items()):
        source_info=helper.audit_part(obj);source_tree,source_points=helper.bvh_points(obj)
        protected=helper.collapse(obj,COMPONENT_BUDGETS[idx]);lod_tree,lod_points=helper.bvh_points(obj)
        errors={}
        for name,points,tree in [('source_to_lod',source_points,lod_tree),('lod_to_source',lod_points,source_tree)]:
            stride=max(1,math.ceil(len(points)/6000));distances=sorted(tree.find_nearest(p)[3] for p in points[::stride]);errors[name]={'sample_count':len(distances),'mean_m':statistics.mean(distances),'p95_m':distances[int((len(distances)-1)*.95)],'max_m':max(distances)}
        lod_info=helper.audit_part(obj)
        if not lod_info['uv_finite'] or lod_info['components']!=1:raise RuntimeError('Component/UV loss')
        report['parts'].append({'source_component':idx,'name':COMPONENT_NAMES[idx],'budget':COMPONENT_BUDGETS[idx],'source':source_info,'lod':lod_info,'protected_boundary_vertices':protected,'surface_error':errors})
        print('RIFLE142_COMPONENT_READY',idx,COMPONENT_NAMES[idx],lod_info['triangles'],flush=True)
    for name,ids in [('Chassepot_Body',[0,2,3,5,6,7,8,9]),('Chassepot_Bolt',[1,4])]:
        bpy.ops.object.select_all(action='DESELECT')
        for idx in ids:pieces[idx].select_set(True)
        bpy.context.view_layer.objects.active=pieces[ids[0]];bpy.ops.object.join();bpy.context.object.name=name;bpy.context.object.data.name=name+'_Mesh'
    for name,coords in report['scaled_blender_world_anchors'].items():
        marker=bpy.data.objects.new(name,None);bpy.context.scene.collection.objects.link(marker);marker.location=coords;marker.empty_display_type='PLAIN_AXES';marker.empty_display_size=.025
    bpy.context.view_layer.update();report['lod']=inspect()
    if report['lod']['triangles']>4000:raise RuntimeError('LOD exceeds 4000 triangles')
    if sum(len(p['components']) for p in report['lod']['parts'])!=10:raise RuntimeError('Original component lost')
    blend=output/'Chassepot_1866_LOD4k.blend';fbx=output/'Chassepot_1866_LOD4k.fbx'
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    bpy.ops.object.select_all(action='DESELECT')
    for obj in bpy.context.scene.objects:
        if obj.type in {'MESH','EMPTY'}:obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'MESH','EMPTY'},use_mesh_modifiers=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='COPY',embed_textures=True,axis_forward='-Z',axis_up='Y')
    report['artifacts']={str(p.name):{'bytes':p.stat().st_size,'sha256':sha(p)} for p in [fbx,blend]}
    write_json(output/'lod-audit.json',report)
    write_json(output/'anchors.json',{k:report[k] for k in ['target_length_m','uniform_scale','authored_axis','raw_blender_world_anchors','scaled_blender_world_anchors','raw_anchor_details','anchor_method','bolt_source_component_indices','body_source_component_indices']})
    print('RIFLE142_FBX_READY',fbx,'triangles',report['lod']['triangles'],flush=True)
    import_source(fbx);roundtrip=inspect();report['roundtrip']=roundtrip
    if roundtrip['triangles']!=report['lod']['triangles'] or {p['name'] for p in roundtrip['parts']}!={'Chassepot_Body','Chassepot_Bolt'}:raise RuntimeError('FBX mesh identity mismatch')
    marker_errors={}
    for name,expected in report['scaled_blender_world_anchors'].items():
        marker=bpy.data.objects.get(name)
        if marker is None or marker.type!='EMPTY':raise RuntimeError('Missing exported anchor '+name)
        error=(marker.matrix_world.translation-Vector(expected)).length;marker_errors[name]=error
        if error>1e-5:raise RuntimeError('FBX marker coordinate mismatch '+name)
    original_hashes=sorted(i['packed_sha256'] for i in raw['images']);actual_hashes=sorted(i['packed_sha256'] for i in roundtrip['images'])
    if original_hashes!=actual_hashes:raise RuntimeError('FBX original embedded texture bytes changed')
    if abs(roundtrip['world_dimensions'][0]-report['lod']['world_dimensions'][0])>1e-5:raise RuntimeError('FBX scale changed on export')
    if abs(roundtrip['world_dimensions'][0]-target_length)>.001:raise RuntimeError('LOD endpoint drift exceeds 1 mm')
    report['roundtrip_marker_errors_m']=marker_errors;report['roundtrip_original_texture_hashes_match']=True;report['roundtrip_passed']=True;report['source_unchanged']=sha(source)==raw['source']['sha256']
    if not report['source_unchanged']:raise RuntimeError('Source modified')
    write_json(output/'lod-audit.json',report)
    print('RIFLE142_ROUNDTRIP_PASS',report['lod']['triangles'],len(marker_errors),'markers',flush=True)
    if render:
        bpy.ops.wm.open_mainfile(filepath=str(blend));render_views(output,normalized_source,'lod',{'side','threequarter'})
        (output/'comparison.html').write_text('<!doctype html><meta charset="utf-8"><title>Chassepot 142 LOD</title><style>body{background:#20262c;color:#eee;font:16px system-ui;margin:24px}img{width:100%;max-width:1400px}</style><h1>Chassepot original 26,318 → '+str(report['lod']['triangles'])+' triangles</h1><p>Original UV, materials and embedded image bytes; uniform 1.31 m length; matched cameras/light.</p>'+''.join('<h2>'+v+'</h2><p>Source</p><img src="source_normalized_'+v+'.png"><p>LOD</p><img src="lod_'+v+'.png">' for v in ['side','threequarter']))


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--source',type=Path,required=True);parser.add_argument('--output',type=Path,required=True);parser.add_argument('--audit-only',action='store_true');parser.add_argument('--render',action='store_true')
    args=parser.parse_args(sys.argv[sys.argv.index('--')+1:]);source=args.source.resolve();output=args.output.resolve();output.mkdir(parents=True,exist_ok=True)
    source_sha=sha(source);import_source(source);report=inspect();report['source']={'path':str(source),'bytes':source.stat().st_size,'sha256':source_sha}
    write_json(output/'source-audit.json',report)
    print('RIFLE142_AUDIT',json.dumps({k:report[k] for k in ['triangles','mesh_count','bounds','world_dimensions','long_axis']},ensure_ascii=False),flush=True)
    for part in report['parts']:
        print('RIFLE142_PART',part['name'],part['triangles'],'triangles',len(part['components']),'components',flush=True)
    if args.audit_only:
        if args.render:report['render_cameras']=render_views(output,report,'source');write_json(output/'source-audit.json',report)
    else:
        build_lod(source,output,report,target_length=1.31,render=args.render)
    assert sha(source)==source_sha

if __name__=='__main__':main()
