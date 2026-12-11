import sys, struct, collections, itertools, hashlib, difflib
from pathlib import Path
from Crypto.Cipher import AES
from Crypto.Protocol.KDF import PBKDF2
ROOT=Path(sys.argv[2])
# Operand counts in Steam build 20282248, including per-game overrides.
COUNTS=[0,0,0,1,1,2,2,0,2,3,1,1,1,0,1,2,1,0,3,1,0,0,0,1,1,2,4,1,1,1,3,0,1,0,2,2,0,1,1,2,1,1,3,0,1,0,0,2,1,2,2,5,1,2,1,2,1,1,3,2,1,1,1,0,0,0,1,1,1,0,1,2,2,0,1,2,0,2,1,7,1,2,1,0,2,2,2,1,0,1,1,2,3,1,1,3,4,3,0,0,1,2,3,0,0,2,1,3,0,1,1,1,3,3,0,0,2,4,2,2,1,0,1,2,0,1,1,1,0]
BREAKS={2,7,8,9,10,13,21,22,36,42,44,45,46,54,69,73,94,120,121}
key=PBKDF2(b'u8DurGE2',b'6BBGizHE',32,1000)
def parse(path):
    encrypted=path.read_bytes()
    data=AES.new(key[:16],AES.MODE_CBC,key[16:]).decrypt(encrypted)
    data=data[:-data[-1]]
    n=struct.unpack_from('<H',data)[0]
    header=4+4*n
    offsets=struct.unpack_from(f'<{n}I',data,4)
    words=memoryview(data)[header:].cast('H')
    blocks={i:(off-header)//2 for i,off in enumerate(offsets) if header<=off<len(data)}
    starts=sorted(set(blocks.values()))
    ends=dict(zip(starts,starts[1:]+[len(words)]))
    counts=COUNTS.copy()
    counts[108]=int(path.parents[1].name=='GS3')
    result={}
    for idx,start in blocks.items():
        pages=[]
        page_start=pos=start
        speaker=-1
        cues=[]
        text=[]
        while pos<ends[start]:
            op=words[pos]
            if op in (5,6,18,19,27,30,39,49,50,76,92,101):
                cues.append(tuple(words[pos:pos+1+counts[op]]))
            if op>128:
                text.append(chr(op-128))
            elif op==14:
                speaker=(words[pos+1]>>8)&127
            elif op==1:
                text.append('\n')
            elif op==127:
                text.append('□')
            if op in BREAKS:
                if ''.join(text).strip():pages.append((page_start,pos,speaker,''.join(text),tuple(cues)))
                text=[]
                cues=[]
                page_start=pos+1+counts[op]
            pos+=1+(counts[op] if op<128 else 0)
        assert pos==ends[start],(path,idx,pos,ends[start])
        if ''.join(text).strip():pages.append((page_start,pos,speaker,''.join(text),tuple(cues)))
        if pages:result[idx]=pages
    return result
def pair(left,right):
    # Animation, sound and stage cues distinguish repeated turns by the same speaker.
    # Pair identical cues first. Fill small intervening gaps only within a speaker.
    sig=lambda p:(p[2],p[4])
    a=[sig(p) for p in left]
    b=[sig(p) for p in right]
    i=j=0
    for m in difflib.SequenceMatcher(None,a,b,autojunk=False).get_matching_blocks():
        x,y=left[i:m.a],right[j:m.b]
        if len(x)==len(y) and all(p[2]==q[2] for p,q in zip(x,y)):
            yield from ((p,[q]) for p,q in zip(x,y))
        elif x and y and min(len(x),len(y))==1 and max(len(x),len(y))<=3 and len({p[2] for p in x+y})==1:
            yield from ((p,y) for p in x)
        for k in range(m.size):
            yield left[m.a+k],[right[m.b+k]]
        i,j=m.a+m.size,m.b+m.size
def main():
    entries=[]
    count=collections.Counter()
    for zh in sorted(ROOT.glob('GS*/scenario/*_s.mdt')):
        en=zh.with_name(zh.name[:-6]+'_u.mdt')
        if not en.exists():continue
        a,b=parse(zh),parse(en)
        for path,other,src,dst in ((zh,en,a,b),(en,zh,b,a)):
            records=[]
            for idx,pages in src.items():
                count['total']+=len(pages)
                for p,qs in pair(pages,dst.get(idx,[])):
                    records.append((p[0],p[1],qs[0][0],qs[-1][1]))
            records.sort()
            assert all(p[1]<=q[0] for p,q in zip(records,records[1:])),path
            count['mapped']+=len(records)
            entries.append((path.relative_to(ROOT).as_posix(),hashlib.sha256(path.read_bytes()).digest(),records))
    with open(sys.argv[1],'wb') as out:
        out.write(b'PWBI'+struct.pack('<i',len(entries)))
        for name,digest,records in entries:
            name=name.encode()
            out.write(struct.pack('<i',len(name))+name+digest+struct.pack('<i',len(records)))
            for record in records:out.write(struct.pack('<4i',*record))
    print(len(entries), count)
if __name__=='__main__':main()
