"""提案の規則の抽象モデル: 1 世代に 1 つの手順（driver）が、生成から撤去まで進む。
node: pc, scope(どの閉鎖に属するか。単一代入), own(自分への Remove が来ている), rdy(Ready に達した), hook(OnStabled が走っている)
協調の口は 3 つだけ: 親の節目を待つ、子の終わりを待つ、scope の 2 つの barrier。
opts: release=解放の失敗も入れる, home=C の OnStabled が P の撤去の完了を待つ, next=同名の次の世代 D(=C') を足す, sib=もう 1 つの NA の子 M"""
import sys
from collections import deque
def mk(opts):
    par={'P':None,'C':'P','N':'C'}
    if opts.get('sib'): par['M']='C'
    if opts.get('next'): par['D']='P'
    if opts.get('deep'): par={'P':None,'C':'P','N':'C','G':'N'}
    na={x for x in par if x in 'NMG'}
    kids={x:[y for y in par if par[y]==x] for x in par}
    def sub(x):
        r=[]
        for y in kids[x]: r+= [y]+sub(y)
        return r
    return par,na,kids,{x:sub(x) for x in par}
TD=['td','pu','b1','ul','b2','af','end']
def explore(opts):
    par,na,kids,sub=mk(opts); nodes=list(par)
    I={n:i for i,n in enumerate(nodes)}
    # state: tuple of node tuples + (faults, ops frozenset, wanted)
    def init():
        ns=[]
        for n in nodes:
            pc={'P':'ready','C':'pre'}.get(n,'wait'); 
            if n=='D': pc='absent'
            ns.append((pc,None,False,n=='P',False,False))   # pc scope own rdy hook hadUnity
        ops=frozenset(['P']+[n for n in nodes if n not in('P','D')]+['W']+(['A'] if 'D' in nodes else []))
        return (tuple(ns),opts.get('faults',1),ops,True)
    viol=set(); s0=init(); seen={s0:None}; q=deque([s0]); stuck=[]
    while q:
        S=q.popleft(); ns,fb,ops,wanted=S
        g=lambda n:ns[I[n]]
        out=[]
        def closeScope(m,x):           # 部分木を 1 つの閉鎖に入れる（単一代入。既に別の閉鎖に居る者は変えない）
            if m[x][1] is not None or m[x][0]=='end': return
            for y in [x]+sub[x]:
                if m[y][1] is None and m[y][0] not in('end','absent'):
                    pc,_,o,r,h,u=m[y]
                    m[y]=(('end' if pc=='wait' else pc),x,o,r,h,u)
        def go(lbl,f,nfb=None,nops=None,nw=None):
            m={n:ns[I[n]] for n in nodes}; f(m)
            T=(tuple(m[n] for n in nodes), fb if nfb is None else nfb, ops if nops is None else nops, wanted if nw is None else nw)
            out.append((lbl,T))
        def setpc(m,x,pc,**k):
            p,s,o,r,h,u=m[x]; m[x]=(pc,k.get('s',s),k.get('o',o),k.get('r',r),k.get('h',h),k.get('u',u))
        parentSettled=lambda m,x: par[x] is None or x not in na or m[par[x]][3] or m[par[x]][1] is not None or m[par[x]][0]=='end'
        # 環境の操作
        for x in nodes:
            if x in ops and g(x)[0] not in('absent',):
                def f(m,x=x):
                    if m[x][0]=='end' or m[x][1] is not None: return
                    if x in na and not parentSettled(m,x): setpc(m,x,m[x][0],o=True)
                    else: closeScope(m,x)
                go('Remove(%s)'%x,f,nops=ops-{x})
        if 'W' in ops and not g('C')[3]:
            def f(m):
                if m['C'][0]=='pre': closeScope(m,'C')       # 取消の token で hook を早く戻す
            go('Withdraw',f,nops=ops-{'W'},nw=False)
        if 'A' in ops and g('C')[1] is not None and g('P')[1] is None:   # 閉じ始めた C の名前への Add は次の世代
            go('Add(C) next',lambda m:setpc(m,'D','queue'),nops=ops-{'A'})
        for x in nodes:
            pc,sc,own,rdy,hook,had=g(x)
            if pc in('absent','end','wait') and not(pc=='wait'): continue
            p=par[x]
            def boundary(m,x=x):      # 段の境界: 閉じるかを 1 か所で見る
                if opts.get('keep') and m[x][0] in('ul1','kids','onl'): return False   # 締切の後は Active まで進む
                if m[x][1] is not None: return True
                if x=='C' and not wanted: closeScope(m,x); return True
                return False
            def step(nextpc,**k):
                def f(m,x=x):
                    if boundary(m): setpc(m,x,'td',**{a:b for a,b in k.items() if a=='u'})
                    else: setpc(m,x,nextpc,**k)
                return f
            def fail(m,x=x):
                closeScope(m,x); setpc(m,x,'td',h=False,u=True)
            if pc=='wait':            # NA の子: 親の PreLoad の後に始まる
                if sc is None and g(p)[1] is None and g(p)[0] in('gate','ul1','kids'): go(x+' start',lambda m,x=x:setpc(m,x,'pre'))
                continue
            if pc=='queue':           # 同名の旧い世代の終わりを待つ
                if g('C')[0]=='end' or sc is not None: go(x+' admitted',step('pre'))
                continue
            if pc=='pre':
                go(x+' PreLoad ok',step('gate'))
                if fb: go(x+' PreLoad throws',fail,nfb=fb-1)
            elif pc=='gate':
                if sc is not None: go(x+' gate closed',step('td'))
                elif x not in na or g(p)[0]=='kids': go(x+' load start',step('ul1'))
            elif pc=='ul1':
                go(x+' Unity loaded',step('kids'))
            elif pc=='kids':
                mine=[y for y in kids[x] if y in na]
                if opts.get('keep'):
                    if any(g(y)[5] for y in mine): go(x+' necessary child failed',fail)
                    elif all(g(y)[3] or g(y)[0] in ['stab']+TD for y in mine) and all(g(y)[3] or g(y)[1] is not None for y in mine): go(x+' kids settled',step('onl'))
                elif sc is not None: go(x+' kids closed',step('td'))
                elif any(g(y)[0] in TD and not g(y)[3] for y in mine): go(x+' necessary child failed',fail)
                elif all(g(y)[3] for y in mine): go(x+' kids ready',step('onl'))
            elif pc=='onl':
                go(x+' OnLoaded ok',step('stab',h=True))
                if fb: go(x+' OnLoaded throws',fail,nfb=fb-1)
            elif pc=='stab':
                if hook and not(opts.get('home') and x=='C' and g('P')[0]!='end'):
                    def f(m,x=x):
                        if opts.get('keep') and m[x][1]==x and g(par[x])[1] is None: setpc(m,x,'ready',h=False,r=True)
                        elif boundary(m): setpc(m,x,'stab',h=False)
                        else: setpc(m,x,'ready',h=False,r=True)
                    go(x+' OnStabled ok',f)
                    if fb and (sc is None or opts.get('keep')): go(x+' OnStabled throws',lambda m,x=x:(closeScope(m,x),setpc(m,x,'stab',h=False,u=True)),nfb=fb-1)
                if sc is not None and not(opts.get('keep') and sc==x and hook and g(par[x])[1] is None): go(x+' Active, closing',lambda m,x=x:setpc(m,x,'td'))
                if opts.get('home') and x=='C' and hook and 'P' in ops and g('P')[1] is None:
                    go('C.OnStabled: await Remove(P)',lambda m:closeScope(m,'P'),nops=ops-{'P'})
            elif pc=='ready':
                if sc is not None: go(x+' Ready, closing',lambda m,x=x:setpc(m,x,'td'))
                elif own:
                    if parentSettled({n:g(n) for n in nodes},x): go(x+' own close',lambda m,x=x:closeScope(m,x))
            elif pc=='td':
                active = True
                root = sc==x
                if root and any(g(y)[0] not in('end','absent') for y in kids[x]): pass
                else: go(x+' PreUnload',lambda m,x=x:setpc(m,x,'pu'))
            elif pc=='pu': go(x+' PreUnload ok',lambda m,x=x:setpc(m,x,'b1'))
            elif pc=='b1':
                mem=[y for y in nodes if g(y)[1]==sc and y!=sc]
                other=[y for y in kids[x] if g(y)[1]!=sc and g(y)[0] not in('end','absent')]
                if (x==sc or all(g(y)[0] in('b1','ul','b2','af','end') for y in mem)) and not other:
                    go(x+' unload start',lambda m,x=x:setpc(m,x,'ul'))
                    for y in mem:
                        if x!=sc and g(y)[0] in('td','pu','stab','onl','ready'): viol.add('barrier1')
            elif pc=='ul':
                go(x+' unloaded',lambda m,x=x:setpc(m,x,'b2'))
                if opts.get('release') and fb: go(x+' unload throws',lambda m,x=x:setpc(m,x,'af'),nfb=fb-1)
            elif pc=='b2':
                mem=[y for y in nodes if g(y)[1]==sc and y!=sc]
                if x==sc or all(g(y)[0] in('b2','af','end') for y in mem): go(x+' AfterUnload',lambda m,x=x:setpc(m,x,'af'))
            elif pc=='af':
                if all(g(y)[0] in('end','absent') for y in kids[x]): go(x+' end',lambda m,x=x:setpc(m,x,'end'))
        # 不変条件
        for x in nodes:
            pc,sc,own,rdy,hook,had=g(x)
            if par[x] and g(par[x])[0]=='end' and pc not in('end','absent'): viol.add('child outlives parent %s'%x)
            if pc=='ready' and sc is None and par[x] and g(par[x])[1] is not None: viol.add('ready under closing')
        prog=[o for o in out if not o[0].startswith(('Remove','Withdraw','Add(C)'))]
        if not prog:
            bad=[x for x in nodes if g(x)[0] not in('ready','end','absent')]+[x for x in nodes if g(x)[0]=='ready' and (g(x)[1] is not None or g(x)[2])]
            if bad: stuck.append((S,bad))
        for l,T in out:
            if T not in seen: seen[T]=(S,l); q.append(T)
    per=set()
    for S in seen:
        for n in nodes:
            if n in('C','N'): per.add((n,S[0][I[n]][1],S[0][I[n]][2],S[3] if n=='C' else None))
    return seen,stuck,viol,per
def tr(seen,t):
    r=[]
    while seen[t]: t,l=seen[t]; r.append(l)
    return r[::-1]
if __name__=='__main__':
    for keep in (0,1):
     print('=== '+('B0: 構造だけ（締切の後は Active / Ready まで進めてから外す。今の契約）' if keep else 'B1: 契約も変える（次の段の境界で巻き戻す）'))
     for name,o in (('基本（現行のモデルと同じ木・操作・失敗 1 回）',{}),('失敗 2 回',{'faults':2}),('解放の失敗も含む',{'release':1}),('解放の失敗も含む・失敗 2 回',{'release':1,'faults':2}),
                   ('OnStabled が祖先の撤去を待つ（Home の形）',{'home':1}),('NA の兄弟 M',{'sib':1}),('NA が 2 段',{'deep':1}),('同名の次の世代',{'next':1}),('同名の次の世代・Home・失敗 2 回',{'next':1,'home':1,'faults':2})):
        o=dict(o,keep=keep); seen,stuck,viol,per=explore(o)
        print(f"{name}: states={len(seen)} stuck={len(stuck)} violations={sorted(viol)} 印の組み合わせ(C と N)={len(per)}")
        if stuck:
            b=min(stuck,key=lambda b:len(tr(seen,b[0]))); print('   shortest:',' -> '.join(tr(seen,b[0])),b[1],b[0])
