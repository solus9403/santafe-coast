"""Validate the shipped Meshy triangle inventory, chunk names and local indices."""
from pathlib import Path
import gzip, hashlib, struct, array, sys
root=Path(__file__).parent
for car,expected in enumerate((2557834,4290170,6358520),1):
    head,*files=(root/f'Assets/Resources/Scan{car}.txt').read_text().splitlines()
    assert int(head)==expected
    total=0
    for name in files:
        raw=(root/'Originals'/name).read_bytes()
        assert name=='scan-'+hashlib.sha256(raw).hexdigest()[:16]+'.bin'
        data=gzip.decompress(raw)
        pos=0
        while pos<len(data):
            n,f=struct.unpack_from('<II',data,pos)
            assert 0<n<65535 and 0<f<=20000
            pos+=8+n*22
            idx=array.array('H',data[pos:pos+6*f])
            if sys.byteorder=='big':idx.byteswap()
            assert len(idx)==3*f and max(idx)<n
            pos+=6*f
            total+=f
    assert total==expected
    print(car,total)
