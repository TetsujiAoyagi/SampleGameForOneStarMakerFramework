"""論理の寿命の層と実体の置き場を重ねた小モデル。木は P(親) - A, B。A には同じ名前の次の世代 A2 がある。
論理の層: 木・hook・閉じ始めだけを知る。実体には「借りる・やめる・返す」の 3 つでしか触らない。
置き場: 名前の枠だけを知る。木も hook も知らない。方針は枠ごとに now(すぐ外す) / keep(領域 P の閉鎖まで残す) / any(いつ外してもよい)。
見る事: 停止、層をまたぐ不変条件、論理の層だけへ射影した到達状態が方針で変わるか。"""
from collections import deque
import sys
N=['P','A','B','A2']; PAR={'P':None,'A':'P','B':'P','A2':'P'}; SLOT={'P':'P','A':'A','B':'B','A2':'A'}; KIDS={'P':['A','B','A2'],'A':[],'B':[],'A2':[]}
GONE=('end','absent')
def explore(pol,mut=None):
    s0=(('run','pre','pre','absent'),(None,)*4,('here','none','none'),('P',None,None),(1,1,1),frozenset(['Remove P','Remove A','Remove B','Add A2']))
    idx={n:i for i,n in enumerate(N)}; sidx={'P':0,'A':1,'B':2}
    seen={s0:None}; q=deque([s0]); stuck=[]; viol=set()
    while q:
        S=q.popleft(); L,sc,sl,ls,fb,ops=S; out=[]
        st=lambda n:L[idx[n]]; scope=lambda n:sc[idx[n]]
        def go(l,f,env=False,fl=None,op=None):
            m=dict(L=list(L),sc=list(sc),sl=list(sl),ls=list(ls)); f(m)
            fb2=list(fb)
            if fl is not None: fb2[fl]-=1
            out.append((l,(tuple(m['L']),tuple(m['sc']),tuple(m['sl']),tuple(m['ls']),tuple(fb2),ops-{op} if op else ops),env))
        def close(m,x):
            for y in [x]+KIDS[x]:
                if m['sc'][idx[y]] is None and m['L'][idx[y]] not in GONE: m['sc'][idx[y]]=x
        def setl(m,n,v): m['L'][idx[n]]=v
        for x in('P','A','B'):
            o='Remove '+x
            if o in ops: go(o,lambda m,x=x:close(m,x) if m['L'][idx[x]]!='end' else None,env=True,op=o)
        if 'Add A2' in ops and scope('A') is not None and scope('P') is None: go('Add A2',lambda m:setl(m,'A2','queue'),env=True,op='Add A2')
        for n in N:
            v=st(n); i=idx[n]; k=sidx[SLOT[n]]; c=scope(n) is not None
            if v=='queue':
                if c: go(n+' 取消',lambda m:setl(m,n,'b'))
                elif st('A')=='end': go(n+' 開始',lambda m:setl(m,n,'pre'))
            elif v=='pre':
                go(n+' PreLoad',lambda m:setl(m,n,'b' if c else 'want'))
                if fb[0]: go(n+' PreLoad 失敗',lambda m:(close(m,n),setl(m,n,'b')),fl=0)
            elif v=='want':
                if c: go(n+' 待ちをやめる',lambda m:setl(m,n,'b'))
                elif sl[k]=='here' and ls[k] is None: go(n+' 借りる',lambda m:(m['ls'].__setitem__(k,n),setl(m,n,'init')))
                elif sl[k]=='broken' or sl[k]=='failed': go(n+' 借りられない',lambda m:(close(m,n),setl(m,n,'b'),m['sl'].__setitem__(k,'none' if sl[k]=='failed' else 'broken')))
            elif v=='init':
                go(n+' OnLoaded',lambda m:setl(m,n,'tear' if c else 'run'))
                if fb[0]: go(n+' OnLoaded 失敗',lambda m:(close(m,n),setl(m,n,'tear')),fl=0)
            elif v=='run' and c: go(n+' 終い始め',lambda m:setl(m,n,'tear'))
            elif v=='tear': go(n+' PreUnload',lambda m:setl(m,n,'b'))
            elif v=='b':
                mem=[y for y in N if scope(y)==scope(n) and y!=n]
                if all(st(y) in('b','after','end') for y in mem) and all(st(y) in('b','after','end','absent') for y in KIDS[n]) or mut=='no-barrier':
                    go(n+' 返す',lambda m:(m['ls'].__setitem__(k,None) if m['ls'][k]==n else None,setl(m,n,'after')))
            elif v=='after' and all(st(y) in GONE for y in KIDS[n]): go(n+' AfterUnload',lambda m:setl(m,n,'end'))
        region=st('P')=='end' or (scope('P') is not None and st('P')=='after')
        for nm,k in sidx.items():
            want=[n for n in N if SLOT[n]==nm and st(n)=='want' and scope(n) is None]
            if sl[k]=='none' and want: go('読込 '+nm,lambda m:m['sl'].__setitem__(k,'loading'))
            if sl[k]=='loading':
                go('読込済 '+nm,lambda m:m['sl'].__setitem__(k,'here'))
                if fb[1]: go('読込失敗 '+nm,lambda m:m['sl'].__setitem__(k,'failed' if want else 'none'),fl=1)
            if sl[k]=='failed' and not want: go('失敗を消す '+nm,lambda m:m['sl'].__setitem__(k,'none'))
            if sl[k]=='here' and ls[k] is None and not want and (pol[nm] in('now','any') or region): go('追い出す '+nm,lambda m:m['sl'].__setitem__(k,'unloading'))
            if sl[k]=='unloading':
                go('解放済 '+nm,lambda m:m['sl'].__setitem__(k,'none'))
                if fb[2]: go('解放失敗 '+nm,lambda m:m['sl'].__setitem__(k,'broken'),fl=2)
        for n in N:
            k=sidx[SLOT[n]]
            if st(n) in('init','run','tear') and (ls[k]!=n or sl[k]!='here'): viol.add('稼働中の世代の実体が無い')
            p=PAR[n]
            if p and st(n) in('init','run','tear') and sl[0]!='here': viol.add('子の稼働中に親の実体が消えた')
            if p and st(p)=='end' and st(n) not in GONE: viol.add('親より長く残る子')
            # 兄弟が終いの途中なのに、同じ閉鎖の誰かの実体が外れ始めた
            for y in N:
                if y!=n and scope(n) is not None and scope(n)==scope(y) and st(n) in('init','run','tear') and st(y) in('after','end') and sl[sidx[SLOT[y]]] in('unloading','none') : viol.add('終いの途中に兄弟の実体が外れた')
        if not [o for o in out if not o[2]]:
            bad=[n for n in N if st(n) not in('run','end','absent')]
            if bad: stuck.append((S,bad))
            if st('P')=='end' and any(x not in('none','broken') for x in sl): stuck.append((S,'領域を閉じたのに実体が残る'))
        for l,T,_ in out:
            if T not in seen: seen[T]=(S,l); q.append(T)
    logic={(S[0],S[1],S[5]) for S in seen}; store={(S[2],tuple(x is not None for x in S[3])) for S in seen}
    return seen,stuck,viol,logic,store
if __name__=='__main__':
    res={}
    for nm,p in(('全部 any（上限）',dict(P='any',A='any',B='any')),('全部 now（厳密）',dict(P='now',A='now',B='now')),('A だけ keep（厳密な親に、残す子と厳密な子）',dict(P='now',A='keep',B='now')),('全部 keep',dict(P='keep',A='keep',B='keep'))):
        seen,stuck,viol,lg,stt=explore(p); res[nm]=lg
        print(f"{nm}: 重ねた状態 {len(seen)} 停止 {len(stuck)} 違反 {sorted(viol)} 論理の層だけ {len(lg)} 置き場だけ {len(stt)}")
    top=res['全部 any（上限）']
    for k,v in res.items(): print(' ',k,'論理の到達状態は上限に含まれる:',v<=top,' 上限と同じ:',v==top)
    seen,stuck,viol,*_=explore(dict(P='now',A='now',B='now'),mut='no-barrier'); print('検査の検査（待ち合わせを外す）違反',sorted(viol))
