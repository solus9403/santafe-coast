"""Bake a bounded-error WebGL mesh, keeping original UVs, normals and group pivots."""
import struct, sys
import numpy as np
import meshoptimizer as mo

before = after = 0
with open(sys.argv[1], 'rb') as src, open(sys.argv[2], 'wb') as dst:
    while key := src.readline():
        n, t = struct.unpack('<ii', src.read(8))
        v = np.fromfile(src, '<f4', 8*n).reshape(n,8)
        ix = np.fromfile(src, '<u4', 3*t)
        before += t
        if t > 96:
            out = np.empty_like(ix)
            ratio = .09 if key.startswith(b'wheel') else .2
            count = mo.simplify(out,ix,v[:,:3].copy(),target_index_count=3*max(48,int(t*ratio)),target_error=.004,
                                options=mo.SIMPLIFY_LOCK_BORDER if key in (b'door_shadow\n',b'shell_shadow\n') else 0)
            if count:
                used, remap = np.unique(out[:count],return_inverse=True)
                v, ix = v[used], remap.astype('<u4')
        assert ix.size % 3 == 0 and ix.max() < len(v)
        dst.write(key+struct.pack('<ii',len(v),ix.size//3))
        v.tofile(dst)
        ix.tofile(dst)
        after += ix.size//3
print(before, after)
