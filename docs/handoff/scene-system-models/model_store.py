"""実体の置き場（1 つの名前の枠）だけのモデル。木・hook・需要を知らない。
枠: none / loading / here / unloading / broken。 借り手は最も一般的な呼び手（いつ求めても、やめても、返してもよい）を G 世代ぶん。
追い出しは「誰も借りていない実体を、いつ外してもよい」という非決定にし、方針はその選択を狭める物として後から当てる。"""
from collections import deque
import sys
def explore(G=3,faults=2,policy='any',mut=None):
    # 借り手: new / wait / hold / (hold した後) gone / failed
    s0=('none',('new',)*G,faults,False,False)      # slot, clients, faults, region の閉鎖, 予算の圧
    seen={s0:None}; q=deque([s0]); viol=set(); dead=[]; edges=set()
    while q:
        S=q.popleft(); slot,cl,fb,closed,press=S; out=[]
        def go(l,slot2=None,cl2=None,fb2=None,cz=None,pr=None,env=False):
            out.append((l,(slot if slot2 is None else slot2, cl if cl2 is None else tuple(cl2), fb if fb2 is None else fb2, closed if cz is None else cz, press if pr is None else pr),env))
        hold=[i for i,c in enumerate(cl) if c=='hold']; wait=[i for i,c in enumerate(cl) if c=='wait']
        def setc(i,v): c=list(cl); c[i]=v; return c
        for i,c in enumerate(cl):
            # 論理の側は同じ名前の世代を直列にする（前の世代が手放すまで次は求めない）
            if c=='new' and not closed and all(x in('gone','failed') for x in cl[:i]): go('求める',cl2=setc(i,'wait'),env=True)
            if c=='wait': go('待ちをやめる',cl2=setc(i,'gone'),env=True)
            if c=='hold': go('手放す',slot2='unloading' if policy=='now' else None,cl2=setc(i,'gone'),env=True)
        if not closed: go('管理領域を閉じる',cz=True,env=True)
        if not press: go('予算の圧',pr=True,env=True)
        # 置き場の遷移
        if slot=='none' and wait: go('読込を始める','loading')
        if slot=='loading':
            go('読込が済む','here' if wait or policy!='now' else 'unloading')
            if fb: go('読込が失敗',slot2='none',cl2=['failed' if c=='wait' else c for c in cl],fb2=fb-1)
        if slot=='here' and wait: go('貸す',cl2=setc(wait[0],'hold'))
        idle= slot=='here' and (mut=='evict-held' or not hold) and not wait
        if idle and {'any':True,'now':True,'budget':press or closed,'region':closed}[policy]: go('追い出す','unloading',pr=False)
        if slot=='unloading':
            go('解放が済む','none')
            if fb: go('解放が失敗','broken',fb2=fb-1)
        if slot=='broken' and wait: go('壊れた枠は断る',cl2=setc(wait[0],'failed'))
        if len(hold)>1: viol.add('二重に貸した')
        if hold and slot!='here': viol.add('貸している実体が無い')
        prog=[o for o in out if not o[2]]
        if not prog:
            if wait: dead.append(S)
            if closed and slot not in('none','broken') and not hold: dead.append(S)
        for l,T,_ in out:
            edges.add((slot,l if not l in('求める','待ちをやめる','手放す','管理領域を閉じる','予算の圧') else '(呼び手)',T[0]))
            if T not in seen: seen[T]=(S,l); q.append(T)
    return seen,dead,viol,{e for e in edges if e[1]!='(呼び手)'}
if __name__=='__main__':
    for p,n in(('any','どの方針でも（追い出しは任意の時）'),('now','厳密: 手放したらすぐ外す'),('budget','予算: 圧がかかった時か領域の閉鎖で外す'),('region','領域の閉鎖まで残す')):
        seen,dead,viol,e=explore(policy=p); print(f"{n}: states {len(seen)} 停止 {len(dead)} 違反 {sorted(viol)} 枠の遷移の種類 {len(e)}")
    seen,dead,viol,e=explore(mut='evict-held'); print('検査の検査（貸している物も追い出す）: 違反',sorted(viol))
    print(sorted(explore()[3]))
