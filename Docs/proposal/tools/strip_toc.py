import re,io,sys
p=sys.argv[1]
s=io.open(p,encoding='utf-8').read()
s,n=re.subn(r'<p class=MsoToc\d\b.*?</p>\s*','',s,flags=re.S)
io.open(p,'w',encoding='utf-8').write(s)
print('removed',n,'left',s.count('MsoToc'))
