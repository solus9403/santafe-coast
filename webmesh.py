"""Bake a bounded-error WebGL mesh, keeping original UVs and group pivots."""
import struct, sys
import numpy as np
import meshoptimizer as mo

def bake_occlusion(parts):
    """Trace cosine-weighted short rays through a 2 cm surface voxel grid."""
    vertices = np.concatenate([v for _,v,_ in parts])
    pos = vertices[:,:3].copy()
    normal = vertices[:,3:6].copy()
    normal /= np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-6)
    grid = np.zeros((160,144,304), dtype=bool)
    def cells(p):
        return tuple(np.clip(np.floor(p*50+[80,20,152]).astype(np.int32),0,np.array(grid.shape)-1).T)
    grid[cells(pos)] = True
    # Fill large triangles between sparse vertices. Leave the glazing transparent.
    for key,v,indices in parts:
        if key in [b'shell_shadow\n',b'door_shadow\n']:
            continue
        tri = v[indices.reshape(-1,3),:3]
        grid[cells(tri.mean(axis=1))] = True
    total = np.zeros(len(pos))
    visible = np.zeros(len(pos))
    for k in range(32):
        h = (k+.5)/16-1
        r = np.sqrt(1-h*h)
        d = np.array([r*np.cos(2.39996*k),h,r*np.sin(2.39996*k)],dtype=np.float32)
        weight = np.maximum((normal*d).sum(axis=1),0)
        ids = np.flatnonzero(weight>0)
        start = pos[ids]+normal[ids]*.018
        blocked = np.zeros(len(ids))
        for step in range(1,9):
            hit = grid[cells(start+d*(step*.022))]
            blocked = np.maximum(blocked,hit*(1-step/10))
        visible[ids] += weight[ids]*(1-blocked)
        total += weight
    ao = np.where(total>.001,visible/np.maximum(.001,total),1)
    print('Vertex visibility percentiles',np.percentile(ao,[5,50,95]))
    return np.rint(ao*255).astype('u1')

parts = []
def polish(v,ix):
    # Joint normal filtering across UV splits and the hinged door boundary.
    xyz,ids=np.unique(np.round(v[:,:3]*10000),axis=0,return_inverse=True)
    ids=ids.ravel()
    x,y,z=(xyz/10000).T
    panel=((abs(x)>.805)&(y>.49)&(y<1.21)&(abs(z)<2.13))|((y>1.16)&(z>1.22)&(abs(x)<.83))
    f=ids[ix].reshape(-1,3)
    a,b=f.ravel(),np.roll(f,1,axis=1).ravel()
    a,b=np.r_[a,b],np.r_[b,a]
    def unit(n):
        return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-8)
    raw=v[:,3:6].copy()
    n=unit(np.stack([np.bincount(ids,c) for c in raw.T],axis=1))
    weights=np.clip(((n[a]*n[b]).sum(1)-.89)*12,0,1)
    for _ in range(5):
        avg=np.stack([np.bincount(a,c[b]*weights,minlength=len(n)) for c in n.T],axis=1)
        n=unit(n*3+avg)
    # Fair broad fender highlights over a wider support, retaining arch lips.
    dz=np.abs(np.abs(z)-1.426)
    arch=np.maximum(dz, y-.38)+.29*np.minimum(dz,np.maximum(0,y-.38))
    region=panel & (dz<.77) & (arch>.435) & (y<1.17) & (np.abs(n[:,0])>.72)
    w=np.clip(((n[a]*n[b]).sum(1)-.76)*6,0,1)*region[b]
    for _ in range(14):
        avg=np.stack([np.bincount(a,c[b]*w,minlength=len(n)) for c in n.T],axis=1)
        n[region]=unit(n*3+avg)[region]
    amount=np.where(panel[ids],.92,.36)*np.clip(((raw*n[ids]).sum(1)-.90)*14,0,1)
    amount[region[ids] & (np.abs(raw[:,0])>.73)]=.97
    v[:,3:6]=unit(raw+(n[ids]-raw)*amount[:,None])

before = after = 0
with open(sys.argv[1], 'rb') as src, open(sys.argv[2], 'wb') as dst:
    while key := src.readline():
        n, t = struct.unpack('<ii', src.read(8))
        v = np.fromfile(src, '<f4', 8*n).reshape(n,8)
        ix = np.fromfile(src, '<u4', 3*t)
        before += t
        if t > 96:
            out = np.empty_like(ix)
            body=key in (b"door_shadow\n",b"shell_shadow\n")
            ratio = .63 if body else .09 if key.startswith(b'wheel') else .54 if b"cockpit" in key else .48 if b"shadow" in key else .2
            count = mo.simplify(out,ix,v[:,:3].copy(),target_index_count=3*max(48,int(t*ratio)),target_error=.001 if body else .004,
                                options=mo.SIMPLIFY_LOCK_BORDER if key in (b'door_shadow\n',b'shell_shadow\n') else 0)
            if count:
                used, remap = np.unique(out[:count],return_inverse=True)
                v, ix = v[used], remap.astype('<u4')
        assert ix.size % 3 == 0 and ix.max() < len(v)
        parts.append((key,v,ix))
        after += ix.size//3
    panels=[(v,ix) for key,v,ix in parts if key in (b"door_shadow\n",b"shell_shadow\n")]
    combined=np.concatenate([v for v,_ in panels])
    offsets=np.cumsum([0]+[len(v) for v,_ in panels])
    polish(combined,np.concatenate([ix+offset for (_,ix),offset in zip(panels,offsets)]))
    for (v,_),start in zip(panels,offsets):
        v[:,3:6]=combined[start:start+len(v),3:6]
    visibility = bake_occlusion(parts)
    # Reuse the full-detail AO bake on a separate view through closed glass.
    extra=[]
    offset=0
    for key,v,ix in parts:
        if key==b'cabin_cockpit\n':
            out=np.empty_like(ix)
            count=mo.simplify(out,ix,v[:,:3].copy(),target_index_count=3*24000,target_error=.012)
            assert count>0 and count%3==0
            used,remap=np.unique(out[:count],return_inverse=True)
            extra.append((b'glimpse_cockpit\n',v[used],remap.astype('<u4')))
            visibility=np.concatenate([visibility,visibility[offset+used]])
            print("Cockpit behind glass",count//3,"faces, seated",ix.size//3)
        offset+=len(v)
    parts.extend(extra)
    dst.write(b'AO01')
    offset = 0
    for key,v,ix in parts:
        dst.write(key+struct.pack('<ii',len(v),ix.size//3))
        v.tofile(dst)
        ix.tofile(dst)
        visibility[offset:offset+len(v)].tofile(dst)
        offset += len(v)
print(before, after)
