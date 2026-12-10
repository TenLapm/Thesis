import re,base64,sys,io
H=sys.argv[1]; F=sys.argv[2]
figs=['p_flow3','p_core','f_build','f_raid_plan','f_wave2','d_architecture','d_tick','d_director','f_wave']
s=io.open(H+'/p.htm',encoding='cp1252').read()
i=[0]
def sub(m):
    n=int(m.group(1))-1
    b=base64.b64encode(open(F+'/'+figs[n]+'.png','rb').read()).decode()
    return 'src="data:image/png;base64,'+b+'"'
s,k=re.subn(r'src="p_files/image(\d+)\.gif"',sub,s)
s=s.replace('charset=windows-1252','charset=utf-8')
io.open(H+'/p_inline.htm','w',encoding='utf-8').write(s)
print('images',k,'size',len(s))
